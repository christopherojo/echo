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
begin()
for x in [-2,2]:
 box((x,0,1.3),(.8,1.2,2.6),'chalk')
 for z in [.16,2.6]:box((x,0,z),(1,1.36,.32),'lime')
 for i in range(32):
  ball((x+rng.uniform(-.4,.4),-.62,rng.uniform(.5,2.9)),(.16,.15,.17),rng.choice(['leaf','moss','bud','petal']))
for j in range(16):
 a=(j+.5)*pi/16
 box((2*cos(a),0,2.75+2*sin(a)),(.72,1.25,.397),'lime' if j%3 else 'chalk',.024,ry(-a))
end('Arch')
# Landing at y=16.75. Arena y=22.75 to 38.75. Exterior causeway returns west.
begin()
for i in range(4):
 for j in range(6):
  box((i-1.5,j-2.5,-.24),(.997,.997,.48),rng.choice(['plaster','lime','chalk']))
for i in [-1,1]:
 for j in range(12):
  box((i*1.74,j*.5-2.75,.005),(.21,.487,.02),'blue' if j%2 else 'turquoise')
 box((i*1.95,0,-.6),(.25,6,.65),'pale')
end('Causeway')
begin()
box((0,0,-.165),(4,4,.31),'ocean')
for j in range(5):
 for k in range(5):
  x=j*.8-1.6;y=k*.8-1.6
  box((x,y,-.027),(.79,.79,.04),rng.choice(['blue','river','ocean','river']))
for j in range(19):
 x=rng.uniform(-1.68,1.68);y=rng.uniform(-1.8,1.8)
 box((x,y,-.003),(rng.uniform(.1,.56),.02,.006),rng.choice(['foam','water']),0)
end('Shallows')
begin()
for j in range(4):
 for k in range(4):
  x=j-1.5;y=k-1.5
  box((x,y,-.13),(.994,.994,.34),rng.choice(['lime','pearl','chalk','pearl']))
for i in [-1,1]:
 for j in range(7):
  x=rng.uniform(-1.92,1.92)
  ball((x,i*1.94,.04),(.16,.087,.031),'pearl')
 for a in range(4):
  box((i*.87,a*.38-.57,.048),(.068,.42,.015),'bronze',.005,rz((a-1.5)*.3*i))
ring((0,0,.052),.43,.025,'brass',count=24)
end('DryShelf')
begin()
box((0,0,-.15),(4,.32,.42),'chalk')
for i in range(8):box((i*.5-1.75,0,.092),(.485,.32,.06),'sand' if i%2 else 'lime')
end('SaltRim')
begin()
box((0,0,-.15),(2,.32,.42),'chalk')
end('Lip')
begin()
box((0,0,-.5),(70,60,.3),'river')
end('Sea')
begin()
for i in range(14):
 x=rng.uniform(-1.4,1.4);y=rng.uniform(-1.2,1.2)
 pole(x,y,-.33,rng.uniform(.41,.78),rng.uniform(.18,.54),'pearl',.084,6)
for j in range(10):
 x=rng.uniform(-.93,.93);y=rng.uniform(-.88,.88)
 rod((x,y,.12),(x*1.24,y*1.24,rng.uniform(.42,1.23)),.09,'lilac',.01,5)
end('Crystals')
begin()
for i in [-1,1]:
 box((i*2.4,0,-.21),(.87,1.62,5.1),'cool')
 box((i*2.4,0,2.28),(1.13,1.86,.35),'lime')
for i in range(16):
 t=(i+.5)*pi/16
 box((2.4*cos(t),0,2.47+2.4*sin(t)),(.91,1.53,.47),'chalk' if i%2 else 'pale',.016,ry(-t))
box((0,0,5.26),(5.75,1.8,.31),'lime')
for i in [-1,1]:box((0,.8*i,5.56),(5.75,.16,.41),'blue')
end('Aqueduct')
begin()
box((0,0,-.35),(8,8,.62),'ocean')
for i in [-1,1]:
 box((3.9*i,0,.041),(.22,8,.21),'chalk')
 box((0,3.9*i,.041),(8,.22,.21),'chalk')
for j in range(55):
 box((rng.uniform(-3.4,3.4),rng.uniform(-3.8,3.8),-.03),(.63,.043,.015),rng.choice(['foam','water','river']),0)
end('Pool')
begin()
for j in range(4):
 box((j-1.5,0,1.44),(.99,.31,2.87),'navy')
 for z in [.3,2.57]:box((j-1.5,-.17,z),(.95,.11,.14),'brass')
ring((0,-.23,1.44),.67,.056,'goldcloth',rx(pi/2))
for i in [-1,1]:rod((0,-.23,1.08),(i*.35,-.23,1.68),.043,'bright')
end('Shortcut')
for n,o in items.items():
 o.data.transform(turn);export([o],root/'FBX'/(o.name+'.fbx'));o.data.transform(turn.inverted())
placements=[]
def put(n,x,y,z=.75,a=0):
 o=bpy.data.objects.new('TL_'+n,items[n].data);demo.objects.link(o)
 o.location=(x,y,z);o.rotation_euler.z=a
 placements.append(dict(module='TL_'+n,position=[x,z,y],yaw=-math.degrees(a)))
def at(n,x,y,z=0,a=0):put(n,x+.8,30.75+y,z+.55,a)
at('Sea',0,4,-1.3)
at('Causeway',0,-11)
for i in [-6,-2,2,6]:
 for j in [-6,-2,2,6]:
  at('DryShelf' if (i,j) in ((-6,-2),(6,2)) else 'Shallows',i,j)
 for s in [-1,1]:
  if i!= -2 or s!= -1:at('SaltRim',8*s,i,0,pi/2)
  if s==1 or abs(i)==6:at('SaltRim',i,8*s)
for x in [-3,3]:at('Lip',x,-8)
for i in [-1,1]:
 for j in range(4):
  if j==3 or (i<0 and j==1):continue
  at('Pool',i*12,8*j-12,-.36)
  at('Crystals',i*10.4,8*j-12,-.1)
for x in range(-3,4):
 at('Aqueduct',x*5.7,17+(x%2)*.22,1.2 if x in [-2,2] else -.7)
 at('Pool',x*8+4,12,-.36)
for j in range(4):at('Aqueduct',19,j*5.7-9,1.3 if j==1 else -.66,pi/2)
at('Shortcut',-8,-2,0,pi/2)
at('Causeway',-11,-2,0,pi/2);at('Arch',-12,-2,0,pi/2)
at('Causeway',-17,-2,0,pi/2)
bpy.context.view_layer.update()
for o in demo.objects:o.matrix_world=turn@o.matrix_world
bpy.context.view_layer.update();export(demo.objects,root/'Pans.fbx')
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
for name,pos,aim in [('Approach',(1,12,5),(1,29,1)),('Duel',(2,18,10),(1,31,0)),('Return',(1,25,5),(-9,29,1)),('Plan',(.8,30,32),(.8,30.75,0))]:
 cam=bpy.data.objects.new(name,bpy.data.cameras.new(name));studio.objects.link(cam)
 cam.location=pos;cam.data.lens=27;cam.rotation_euler=(V(aim)-V(pos)).to_track_quat('-Z','Y').to_euler()
 sc.camera=cam;sc.render.filepath=str(root/(name+'.png'))
 bpy.ops.render.render(write_still=True)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Pans.blend'),compress=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
for name in items:
 bpy.ops.import_scene.fbx(filepath=str(root/'FBX'/('TL_'+name+'.fbx')))
 o=bpy.context.selected_objects[0]
 assert len(o.data.polygons)==spec[name]['triangles'],name
 bpy.data.objects.remove(o,do_unlink=True)
bpy.ops.import_scene.fbx(filepath=str(root/'Pans.fbx'))
assert len(bpy.context.selected_objects)==len(placements)
print('PASS',len(items),len(placements))
