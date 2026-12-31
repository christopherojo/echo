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
rod((-.66,0,0),(.66,0,0),.065,'bronze')
pole(0,0,-.18,.19,.09,'brass')
for z,h,r,t,m in [(-.83,.06,.46,.45,'bright'),(-.77,.14,.45,.33,'brass'),(-.63,.34,.33,.26,'brass'),(-.29,.12,.26,.14,'brass'),(-.35,.035,.29,.28,'bright'),(-.71,.035,.42,.39,'bronze')]:
 pole(0,0,z,h,r,m,t,16)
ball((0,0,-.87),(.1,.1,.14),'bronze',2)
for s in (-1,1):
 rod((0,-.337,-.61),(.15*s,-.258,-.43),.036,'bright')
finish('Bell','axle centre, swing about local X')
begin()
for s in (-1,1):
 x=s*.62
 box((x,0,.99),(.16,.22,1.98),'wood')
 box((x,0,.145),(.37,.6,.29),'sand')
 for h in (.34,1.58,1.83):box((x,0,h),(.2,.26,.09),'brass',.01)
 rod((x,-.14,1.7),(x,.14,1.7),.09,'bronze')
box((0,0,1.97),(1.67,.32,.16),'oak')
box((0,0,2.07),(1.76,.39,.07),'turquoise')
end('Stand')
begin()
rod((0,.1,0),(0,-.09,0),.5,'bronze',n=16)
rod((0,-.09,0),(0,-.15,0),.39,'navy',n=16)
ring((0,-.15,0),.41,.05,'brass',rx(pi/2))
for s in (-1,1):
 rod((0,-.16,-.18),(.21*s,-.16,.12),.06,'bright')
finish('Receiver','face centre, brighten on signal')
begin()
for i in range(8):
 box(((i-3.5)*.5,0,1.74),(.495,.22,3.48),'oak' if i%2 else 'wood')
for z in (.22,1.55,3.18):
 box((0,0,z),(4,.36,.19),'navy')
 for x in (-1.8,-.25,.25,1.8):ball((x,-.18,z),(.075,.055,.075),'brass')
box((0,-.19,1.55),(.69,.11,.69),'brass',.03,ry(pi/4))
box((0,-.26,1.55),(.47,.08,.47),'turquoise',.03,ry(pi/4))
end('LiftGate')
begin()
for s in (-1,1):
 for i in range(7):
  box((s*2.72,0,.28+i*.56),(1.44,1.42,.56),'sand' if i%2 else 'plaster')
 box((s*2.72,0,4.07),(1.65,1.68,.3),'lime')
 box((s*2.72,-.76,2.7),(.78,.07,2.42),'turquoise')
 for dx in (-.31,.31):box((s*2.72+dx,-.81,2.7),(.06,.04,2.36),'pearl',.008)
box((0,0,3.82),(4,.92,.64),'sand')
box((0,0,4.17),(4,.99,.12),'lime')
end('Portal')
def pave(name,w,d):
 begin()
 for i in range(w):
  for j in range(d):box((i-(w-1)/2,j-(d-1)/2,-.24),(1,1,.48),rng.choice(['sand','sand','chalk','plaster']))
 end(name)
pave('Bridge',4,4);pave('Court',12,12)
begin()
box((0,0,-.24),(4,4,.48),'sand')
end('Exit')
begin()
for i in (-1.5,-.5,.5,1.5):
 box((0,i,.24),(.42,1,.48),'plaster')
box((0,0,.54),(.46,4,.12),'lime')
end('Curb')
begin()
box((0,0,.008),(.13,4.69,.016),'brass',.004)
for z in (-1.9,-.4,1.1):box((0,z,.02),(.24,.24,.024),'bright',.008,rz(pi/4))
end('Conduit')
for n,o in items.items():
 o.data.transform(turn);export([o],root/'FBX'/(o.name+'.fbx'));o.data.transform(turn.inverted())
placements=[]
def put(n,x,y,z=.75,a=0):
 o=bpy.data.objects.new('TL_'+n,items[n].data);demo.objects.link(o)
 o.location=(x,y,z);o.rotation_euler.z=a
 placements.append(dict(module='TL_'+n,position=[x,z,y],yaw=-math.degrees(a)))
put('Bridge',12,341.5);put('Court',12,349.5);put('Exit',12,357.5)
put('Portal',12,356);put('LiftGate',12,356)
for s in (-1,1):
 x=12+s*2.5
 put('Stand',x,350);put('Bell',x,350,2.45)
 put('Receiver',12+s*2.72,355.07,3.5)
 put('Conduit',x,352.55)
 for y in (341.5,357.5):put('Curb',12+s*2.23,y)
 for y in (345.5,349.5,353.5):put('Curb',12+s*5.77,y)
 for y in (343.73,355.27):put('Curb',12+s*4,y,a=pi/2)
bpy.context.view_layer.update()
for o in demo.objects:o.matrix_world=turn@o.matrix_world
bpy.context.view_layer.update();export(demo.objects,root/'TideLock.fbx')
for o in demo.objects:o.matrix_world=turn.inverted()@o.matrix_world
bpy.context.view_layer.update()
(root/'modules.json').write_text(json.dumps(dict(unity=placements,modules=spec,palette=palette),indent=2))
kit.hide_render=kit.hide_viewport=True
sc.world=bpy.data.worlds.new('Mist');sc.world.color=(.52,.42,.72)
sun=bpy.data.objects.new('Sun',bpy.data.lights.new('Sun','SUN'));studio.objects.link(sun)
sun.rotation_euler=(.64,-.62,-.5);sun.data.energy=3.4;sun.data.angle=.15;sun.data.color=(1,.83,.64)
sc.render.engine='CYCLES';sc.cycles.samples=3;sc.cycles.max_bounces=2;sc.cycles.use_denoising=True
sc.render.resolution_x=1440;sc.render.resolution_y=810;sc.render.resolution_percentage=100
for name,pos,aim in [('TideLock',(11,341,5.7),(12,351.5,1.8))]:
 cam=bpy.data.objects.new(name,bpy.data.cameras.new(name));studio.objects.link(cam)
 cam.location=pos;cam.data.lens=27;cam.rotation_euler=(V(aim)-V(pos)).to_track_quat('-Z','Y').to_euler()
 sc.camera=cam;sc.render.filepath=str(root/(name+'.png'))
 bpy.ops.render.render(write_still=True)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'TideLock.blend'),compress=True)
