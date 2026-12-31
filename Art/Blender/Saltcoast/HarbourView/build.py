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
 m=bpy.data.materials.new('HV_'+name)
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
 me=bpy.data.meshes.new('HV_'+name)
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
# A repeating coastal silhouette, seen progressively closer as the party heads north.
begin()
for j in range(17):
 a=tau*j/17;r=rng.uniform(2.9,4.9)
 x=r*cos(a);y=r*sin(a)
 h=rng.uniform(.2,3.7)
 pole(x,y,-6,h+6,rng.uniform(1.4,2.5),rng.choice(['cliff','ash','cool']),1.25,6)
 ball((x,y,h), (1.6,1.8,.62),'moss',1)
pole(0,0,-7,11,5.4,'stone',4.3,10)
for i in range(3):
 x=i*2.44-2.44;h=rng.uniform(2.8,5)
 box((x,0,3.5+h*.5),(2.46,4.1,h),'pearl')
 for side in [-1,1]:
  box((x,side*1.05,h+3.95),(2.77,2.58,.24),'blue' if i!=1 else 'tile',.03,rx(-side*.46))
  for k in [-1,1]:
   box((x+k*.54,side*2.07,h+2.19),(.52,.12,.95),'navy')
   box((x+k*.54,side*2.15,h+1.68),(.74,.3,.17),'lime')
 for j in range(11):
  ball((x+rng.uniform(-1,1),-2.25,rng.uniform(3.7,4.6)),(.37,.32,.38),rng.choice(['bloom','bud','leaf']))
end('Cove')
begin()
for z,h,r,m,t in [(-7,10,5,'cliff',3.7),(3,15,3.43,'pearl',2.25),(18,1,3.28,'brass',3.31),(19,3.5,2.4,'navy',2.4),(22.5,3,3.34,'blue',.28)]:
 pole(0,0,z,h,r,m,t,12)
for i in range(12):
 a=tau*i/12
 pole(2.53*cos(a),2.53*sin(a),19,3.6,.16,'lime')
 box((2.41*cos(a),2.41*sin(a),20.5),(.14,.89,1.97),'bright',.02,rz(a))
for z in (7,12,16):
 ring((0,0,z),3.43-(z-3)*.078,.14,'blue',count=12)
pole(0,0,25,3,.09,'brass')
for j in range(12):box((j*.38,0,27.2+.24*sin(j*.68)),(.41,.1,1.2-.058*j),'salmon',0)
end('Beacon')
begin()
for x in [-5]:
 box((x,0,-1.6),(1.5,1.88,19),'cool')
 box((x,0,7),(2,2.26,.83),'chalk')
for j in range(15):
 a=pi*(j+.5)/15
 box((4.95*cos(a),0,2+4.95*sin(a)),(1.17,1.52,1.06),'stone' if j%3 else 'lime',.03,ry(-a))
box((0,0,8.31),(10,2,.73),'chalk')
for sign in [-1,1]:box((0,sign*.87,9),(10,.23,.82),'pearl')
end('Arcade')
begin()
for j in range(19):
 x=rng.uniform(-11,11);y=rng.uniform(-7,7)
 pole(x,y,-12,rng.uniform(19,32),5.3,'slate',rng.uniform(.71,3.94),7)
end('HazeBluff')
begin()
for j in range(18):
 x=rng.uniform(-4,4);y=rng.uniform(-2,2)
 ball((x,y,0),(rng.uniform(.46,1.27),.052,.022),'foam' if j%4==0 else 'water')
end('Whitecaps')
begin()
box((0,0,-.19),(315,330,.38),'ocean')
end('Bay')
begin()
for j in range(16):
 x=j*.22
 limb([(x,0,0),(x,.6,-.41),(x,.98,-2.1),(x,1.3,-6.8),(x,1.8,-10.8)],[.16,.15,.14,.15,.08],rng.choice(['water','foam','river']))
for j in range(32):
 ball((rng.uniform(0,3.5),rng.uniform(1,2.3),-10.47),(.61,.5,.44),'foam')
end('Overflow')
for n,o in items.items():
 o.data.transform(turn);export([o],root/'FBX'/(o.name+'.fbx'));o.data.transform(turn.inverted())
placements=[]
def put(n,x,y,z=.75,a=0):
 o=bpy.data.objects.new('HV_'+n,items[n].data);demo.objects.link(o)
 o.location=(x,y,z);o.rotation_euler.z=a
 placements.append(dict(module='HV_'+n,position=[x,z,y],yaw=-math.degrees(a)))
put('Bay',12,370,-1.72)
for side in [-1,1]:
 for j in range(6):
  put('HazeBluff',12+side*rng.uniform(56,74),309+j*26,-2)
 for j in range(5):
  put('Cove',12+side*rng.uniform(21,35),322+j*19,-1.65,side*rng.uniform(-.58,.58))
 for j in range(8):
  put('Arcade',12+side*36,337+j*10,-1.36,pi/2)
 for j in range(21):
  put('Whitecaps',12+side*rng.uniform(12,31),rng.uniform(313,413),-1.68)
for j in range(9):
 put('Arcade',-28+j*10,422,0)
for j in range(10):put('HazeBluff',-67+j*16,461+9*sin(j*4),-4+5*cos(j))
for j in range(5):put('Cove',-24+j*17,436+6*sin(j*3.6),-1.65)
put('Beacon',21,430,-1.7)
put('Overflow',1,422,8.9,pi)
put('Overflow',-22.2,359,8.9,-pi/2)
bpy.context.view_layer.update()
for o in demo.objects:o.matrix_world=turn@o.matrix_world
bpy.context.view_layer.update();export(demo.objects,root/'HarbourView.fbx')
for o in demo.objects:o.matrix_world=turn.inverted()@o.matrix_world
bpy.context.view_layer.update()
(root/'modules.json').write_text(json.dumps(dict(unity=placements,modules=spec,palette=palette),indent=2))
for folder,source in [('Upper','01   Tide Lock'),('Market','01   Market'),('SeaCourt','01   Tide Lock')]:
 with bpy.data.libraries.load(str(root.parent/folder/(folder+'.blend'))) as (src,dst):
  dst.collections=[source]
 c=dst.collections[0];sc.collection.children.link(c)
 for obj in c.objects:
  if obj.name.startswith(('TL_Ward','TL_Cliffs')):obj.hide_render=obj.hide_viewport=True
kit.hide_render=kit.hide_viewport=True
sc.world=bpy.data.worlds.new('Mist');sc.world.color=(.65,.77,1.12)
sun=bpy.data.objects.new('Sun',bpy.data.lights.new('Sun','SUN'));studio.objects.link(sun)
sun.rotation_euler=(.64,-.62,-.5);sun.data.energy=3.4;sun.data.angle=.15;sun.data.color=(1,.83,.64)
sc.render.engine='CYCLES';sc.cycles.samples=3;sc.cycles.max_bounces=2;sc.cycles.use_denoising=True
sc.render.resolution_x=1440;sc.render.resolution_y=810;sc.render.resolution_percentage=100
sc.render.resolution_percentage=65
sc.cycles.samples=2
for name,pos,aim in [('Market',(7,307,9),(14,321,1)),('OpenWater',(5,368,10),(15,380,1)),('Court',(10,382,8),(12,395,1.5)),('Reveal',(12,381,9),(12,406,8.8)),('Plan',(0,285,112),(12,366,0))]:
 cam=bpy.data.objects.new(name,bpy.data.cameras.new(name));studio.objects.link(cam)
 cam.location=pos;cam.data.lens=27;cam.rotation_euler=(V(aim)-V(pos)).to_track_quat('-Z','Y').to_euler()
 sc.camera=cam;sc.render.filepath=str(root/(name+'.png'))
 bpy.ops.render.render(write_still=True)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'HarbourView.blend'),compress=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
for name in items:
 bpy.ops.import_scene.fbx(filepath=str(root/'FBX'/('HV_'+name+'.fbx')))
 o=bpy.context.selected_objects[0]
 assert len(o.data.polygons)==spec[name]['triangles'],name
 bpy.data.objects.remove(o,do_unlink=True)
bpy.ops.import_scene.fbx(filepath=str(root/'HarbourView.fbx'))
assert len(bpy.context.selected_objects)==len(placements)
print('PASS',len(items),len(placements))
