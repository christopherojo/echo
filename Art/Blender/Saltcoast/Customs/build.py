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
for i in (-1,1):
 box((0,i*.52,.26),(2,.24,.52),'oak')
 box((0,i*.52,1.16),(.26,.26,2.12),'wood')
 for j in (-1,1):rod((j*.88,i*.52,.5),(0,i*.52,1.34),.11,'oak')
box((0,0,-1.6),(2.4,3.8,3.2),'stone')
rod((0,0,0),(0,0,4.85),.23,'oak',.15)
rod((0,0,3.25),(3.6,0,4.35),.17,'wood')
rod((0,0,1.94),(2.8,0,4.1),.13,'oak')
rod((0,0,4.8),(3.6,0,4.35),.042,'bark')
for z in (1.8,2.12,3.2,3.5,4.76):pole(0,0,z,.14,.25,'brass')
for x,z in [(0,3.36),(3.5,4.35)]:
 rod((x,-.32,z),(x,.32,z),.25,'bronze')
 rod((x,-.35,z),(x,.35,z),.12,'bright')
rod((0,-.27,1.3),(0,-.27,3.55),.04,'bark')
rod((0,-.27,3.55),(3.5,-.27,4.55),.04,'bark')
rod((3.5,-.27,4.55),(3.5,-.27,2.8),.04,'bark')
for j in (-1,1):
 for k in (-1,1):rod((3.5,-.27,2.8),(3.5+j*.56,-.27+k*.56,2),.032,'bark')
end('Derrick')
begin()
rod((0,-.84,0),(0,.78,0),.21,'bark')
for i in range(12):rod((0,i*.065-.4,0),(0,i*.065-.35,0),.26,'sand')
ring((0,-.83,0),.62,.072,'brass',rx(pi/2))
for i in range(8):
 a=i*pi/4
 rod((0,-.83,0),(.72*cos(a),-.83,.72*sin(a)),.046,'oak')
rod((.54,-.83,0),(.54,-1.22,0),.062,'bronze')
finish('Drum','local Z axle in Unity')
begin()
for j in range(5):box((0,0,.11+j*.22),(1.1,1.1,.216),'oak' if j%2 else 'wood')
for i in (-.43,.43):
 box((i,0,.55),(.094,1.15,1.15),'bronze')
 box((0,i,.55),(1.15,.09,1.16),'bronze')
box((0,0,.55),(1.17,1.17,.19),'salmon')
for j in (-1,1):rod((0,j*.57,.55),(0,j*.61,.55),.15,'brass')
end('SealedCargo')
begin()
box((0,0,0),(110,120,.1),'river')
for i in range(500):
 box((rng.uniform(-50,50),rng.uniform(-50,50),.055),(rng.uniform(.3,3),.07,.01),rng.choice(['foam','turquoise','ocean']),0)
end('Harbour')
begin()
for i in range(7):
 x=i*3.6-11
 h=rng.uniform(3,7)
 box((x,0,h/2),(3.6,5,h),'pearl' if i%2 else 'lime')
 for j in (-1,1):
  box((x,j*1.32,h+.36),(3.9,2.95,.2),'blue' if i%3 else 'turquoise',.035,rx(-j*.32))
  for k in (-1,1):
   box((x+k*.87,j*2.51,h-1.2),(.77,.16,1.29),'navy')
   box((x+k*.87,j*2.61,h-1.91),(.95,.35,.14),'chalk')
box((0,0,-2),(27,7,4),'cool')
end('PortRow')
begin()
rod((-3,0,.45),(3,0,.45),.83,'oak',n=8)
pole(0,0,.7,7,.091,'wood')
prism([(-2.6,0,1.6),(-.22,0,7.4),(-.22,0,1.6)],[(-2.6,.08,1.6),(-.22,.08,7.4),(-.22,.08,1.6)],'pearl')
prism([(.22,0,1.6),(.22,0,6),(2.7,0,1.6)],[(.22,.08,1.6),(.22,.08,6),(2.7,.08,1.6)],'salmon')
end('Sailboat')
for n,o in items.items():
 o.data.transform(turn);export([o],root/'FBX'/(o.name+'.fbx'));o.data.transform(turn.inverted())
placements=[]
def put(n,x,y,z=.75,a=0):
 o=bpy.data.objects.new('TL_'+n,items[n].data);demo.objects.link(o)
 o.location=(x,y,z);o.rotation_euler.z=a
 placements.append(dict(module='TL_'+n,position=[x,z,y],yaw=-math.degrees(a)))
put('Harbour',12,373,-2.4)
put('Derrick',19,365.5)
put('Drum',19,365.5,2.05)
put('SealedCargo',22.5,365.23,1.65)
for x,y,z in [(8,364,.75),(8,365.2,.75),(8,364.6,1.88),(16,369,.75)]:put('SealedCargo',x,y,z)
for i in (-1,1):
 for j in range(3):put('PortRow',12+i*(34+j*5),364+j*4,-1+j*3,pi/2)
 for j in range(2):put('Sailboat',12+i*(14+3*j),370+10*j,-2.2,i*.75)
bpy.context.view_layer.update()
for o in demo.objects:o.matrix_world=turn@o.matrix_world
bpy.context.view_layer.update();export(demo.objects,root/'Customs.fbx')
for o in demo.objects:o.matrix_world=turn.inverted()@o.matrix_world
bpy.context.view_layer.update()
(root/'modules.json').write_text(json.dumps(dict(unity=placements,modules=spec,palette=palette),indent=2))
with bpy.data.libraries.load(str(root.parent/'Upper'/'Upper.blend')) as (src,dst):
 dst.collections=['01   Tide Lock']
sc.collection.children.link(dst.collections[0])
for obj in dst.collections[0].objects:
 if obj.name.startswith('TL_Arcade') and obj.location.x>12 and abs(obj.location.y-365.5)<.1:obj.hide_render=obj.hide_viewport=True
kit.hide_render=kit.hide_viewport=True
sc.world=bpy.data.worlds.new('Mist');sc.world.color=(.52,.42,.72)
sun=bpy.data.objects.new('Sun',bpy.data.lights.new('Sun','SUN'));studio.objects.link(sun)
sun.rotation_euler=(.64,-.62,-.5);sun.data.energy=3.4;sun.data.angle=.15;sun.data.color=(1,.83,.64)
sc.render.engine='CYCLES';sc.cycles.samples=3;sc.cycles.max_bounces=2;sc.cycles.use_denoising=True
sc.render.resolution_x=1440;sc.render.resolution_y=810;sc.render.resolution_percentage=100
sc.render.resolution_percentage=65
for name,pos,aim in [('Approach',(10,360,4.9),(17,366,2.3)),('Wharf',(12,364,3.3),(21,366,2.7))]:
 cam=bpy.data.objects.new(name,bpy.data.cameras.new(name));studio.objects.link(cam)
 cam.location=pos;cam.data.lens=27;cam.rotation_euler=(V(aim)-V(pos)).to_track_quat('-Z','Y').to_euler()
 sc.camera=cam;sc.render.filepath=str(root/(name+'.png'))
 bpy.ops.render.render(write_still=True)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Customs.blend'),compress=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
for name in items:
 bpy.ops.import_scene.fbx(filepath=str(root/'FBX'/('TL_'+name+'.fbx')))
 o=bpy.context.selected_objects[0]
 assert len(o.data.polygons)==spec[name]['triangles'],name
 bpy.data.objects.remove(o,do_unlink=True)
bpy.ops.import_scene.fbx(filepath=str(root/'Customs.fbx'))
assert len(bpy.context.selected_objects)==len(placements)
print('PASS',len(items),len(placements))

