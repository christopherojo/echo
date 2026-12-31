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
 m=bpy.data.materials.new('ST_'+name)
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
 me=bpy.data.meshes.new('ST_'+name)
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
pole(0,0,-.08,2.72,.41,'bark',.325,11)
for j in range(9):
 a=j*tau/9
 rod((.375*cos(a),.375*sin(a),.1),(.305*cos(a),.305*sin(a),2.61),.048,'oak')
 rod((.73*cos(a),.73*sin(a),.04),(.31*cos(a),.31*sin(a),.65),.14,'bark',.08)
for z in [.27,.37,1.16,1.72,2.11,2.25]:pole(0,0,z,.086,.438,'brass' if z<1 else 'sand',n=12)
for z in [1.28,1.54]:ring((0,0,z),.416,.032,'vein')
rod((0,0,1.81),(.22,.39,3.39),.19,'oak',.028)
for j in range(12):
 a=j*tau/12
 ball((.43*cos(a),.41*sin(a),2.71+.17*cos(3*a)),(.34,.34,.24),'moss' if j%2 else 'leaf')
end('Catch')
begin()
limb([(-1.47,0,.11),(-.51,.08,0),(.63,-.018,.04),(1.51,.16,.09)],[.063,.167,.123,.04],'oak')
for i in [-1,1]:
 rod((i*.53,0,.07),(i*.98,-.29,.16),.11,'bark',.026)
 for j in range(8):
  ball((i*(.88+j*.068),rng.uniform(-.3,.3),.12),(.22,.18,.086),'leaf' if j%2 else 'bud')
end('Bough')
begin()
for d in [-1,1]:
 box((0,.45*d,.018),(3.3,.04,.027),'vein',.004)
for i in [-1,0,1]:
 for d in [-1,1]:
  rod((i-.16,d*.14,.023),(i+.16,-d*.14,.023),.026,'sand')
end('Shadow')
for n,o in items.items():
 o.data.transform(turn);export([o],root/'FBX'/(o.name+'.fbx'));o.data.transform(turn.inverted())
kit.hide_render=kit.hide_viewport=True
def spawn(n,x,y,z):
 o=bpy.data.objects.new(n,items[n].data);demo.objects.link(o);o.location=(x,y,z);return o
for i in [-1,1]:spawn('Catch',i*4,17-i*4,0)
with bpy.data.libraries.load(str(root.parent/'RootHall'/'RootHall.blend')) as (src,dst):
 dst.collections=[n for n in src.collections if n.startswith('01')]
for c in dst.collections:
 sc.collection.children.link(c)
 for obj in c.objects:
  if obj.name.startswith('RH_Gate'):obj.animation_data_clear();obj.location.z=0
  if obj.name.startswith('RH_LogRoad'):obj.animation_data_clear();obj.location.z=0
with bpy.data.libraries.load(str(root/'BelfryStag.blend')) as (src,dst):
 dst.objects=['BelfryStag','StagRig']
 dst.actions=src.actions
for obj in dst.objects:sc.collection.objects.link(obj)
rig=dst.objects[1]
# World-scale player proxies from current Unity skinned guard, one snapshot per player.
for i in range(2):
 with bpy.data.libraries.load(str(root.parents[1]/'OpeningCast'/'Recovery'/'ReformPreview.blend')) as (src,dst):
  dst.objects=['Armature','EchoGuard','Greatsword']
 for o in dst.objects:sc.collection.objects.link(o)
 guard=dst.objects[0]
 # Preview has shader reveal. Freeze the end pose via NLA strip.
 a=guard.animation_data.action
 guard.animation_data_clear()
 guard.animation_data_create()

 hold=guard.animation_data.nla_tracks.new().strips.new('Idle',-22,a)
 guard.location=((-2.4,16.6,.02),(2.1,13.1,.02))[i]
 guard.rotation_euler.z+=(-.36,1.1)[i]
 for o in dst.objects[1:]:
  for m in o.data.materials:
   if m and m.node_tree:
    m.node_tree.animation_data_clear()
    for node in m.node_tree.nodes:
     if node.type=='MATH' and node.operation=='LESS_THAN':node.inputs[1].default_value=-.5
 bpy.ops.mesh.primitive_torus_add(major_radius=.46,minor_radius=.032,location=guard.location+V((0,0,.068)))
 m=bpy.data.materials.new('Ring');m.use_nodes=True
 b=m.node_tree.nodes.get('Principled BSDF')
 b.inputs['Emission Color'].default_value=[(1,.44,.08,1),(.02,.78,1,1)][i];b.inputs['Emission Strength'].default_value=2.5
 bpy.context.object.data.materials.append(m)
sc.world=bpy.data.worlds.new('Mist');sc.world.color=(.52,.42,.72)
sun=bpy.data.objects.new('Sun',bpy.data.lights.new('Sun','SUN'));studio.objects.link(sun)
sun.rotation_euler=(.64,-.62,-.5);sun.data.energy=3.4;sun.data.angle=.15;sun.data.color=(1,.83,.64)
sc.render.engine='CYCLES';sc.cycles.samples=3;sc.cycles.max_bounces=2;sc.cycles.use_denoising=True
sc.render.resolution_x=1440;sc.render.resolution_y=810;sc.render.resolution_percentage=100
sc.render.resolution_percentage=65
rig.animation_data_clear();track=rig.animation_data_create().nla_tracks.new()
sc.render.fps=30
start=1
for n,reps in [('Listen',1),('Canopy',1),('Rake',1),('Scrape',1),('Charge',2),('Snag',1),('Kneel',1)]:
 a=bpy.data.actions[n];strip=track.strips.new(n,start,a);strip.repeat=reps
 print(n,start,strip.frame_end)
 start=int(strip.frame_end)
sc.frame_end=start
# Charge runs frames 210–246, endpoint determined by right inner tine.
dir=V((.44,-math.sqrt(1-.44**2),0));lateral=V((-dir.y,dir.x,0))
endpos=V((4,13,0))-dir*2.5634-lateral*.57
startpos=endpos-dir*5.76
rig.rotation_euler.z=math.asin(.44)
for f,p in [(210,startpos),(246,endpos)]:
 rig.location=p;rig.keyframe_insert(data_path='location',frame=f)
for c in rig.animation_data.action.fcurves:
 for k in c.keyframe_points:k.interpolation='LINEAR'
for x,y,a,delay in [(1.3,16.6,.28,0),(-2.7,14.5,-.35,8)]:
 b=spawn('Bough',x,y,6);b.rotation_euler.z=a
 mark=spawn('Shadow',x,y,.024);mark.rotation_euler.z=a
 for f,h,sz in [(1,7,0),(86,7,0),(87,6,1),(95,4.6,1),(100,2.6,1),(104,.16,1),(107,.44,1),(111,.16,1),(117,.16,1),(127,.02,0)]:
  b.location.z=h;b.scale=(sz,)*3
  b.keyframe_insert(data_path='location',frame=f+delay);b.keyframe_insert(data_path='scale',frame=f+delay)
 for f,sz in [(1,0),(81,0),(86,1),(103,1),(104,0)]:
  mark.scale=(sz,)*3;mark.keyframe_insert(data_path='scale',frame=f+delay)
cam=bpy.data.objects.new('Shared',bpy.data.cameras.new('Shared'));studio.objects.link(cam)
sc.camera=cam;cam.location=(1,5.6,9.8);cam.data.lens=30;cam.rotation_euler=(V((0,17,1))-cam.location).to_track_quat('-Z','Y').to_euler()
sc.world.color=(.46,.48,.64);sc.view_settings.exposure=.65;sc.cycles.samples=2
for f in [55,96,142,207,235,246,265,372]:
 sc.frame_set(f)
 if f==246:
  pos=rig.matrix_world@rig.pose.bones['Rack1'].matrix@V((.57,-.64,.61))
  print('Catch',pos);assert math.hypot(pos.x-4,pos.y-13)<.04
 sc.render.filepath=str(root/f'Court{f}.png');bpy.ops.render.render(write_still=True)
sc.frame_set(55)
cam.location=(6,13,4.8);cam.data.lens=44;cam.rotation_euler=(V((.3,20,2.1))-cam.location).to_track_quat('-Z','Y').to_euler()
sc.render.filepath=str(root/'Stag.png');bpy.ops.render.render(write_still=True)
cam.location=(1,5.6,9.8);cam.data.lens=30;cam.rotation_euler=(V((0,17,1))-cam.location).to_track_quat('-Z','Y').to_euler()
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Encounter.blend'),compress=True)
for name in items:
 bpy.ops.wm.read_factory_settings(use_empty=True)
 bpy.ops.import_scene.fbx(filepath=str(root/'FBX'/('ST_'+name+'.fbx')))
 assert len(bpy.context.selected_objects[0].data.polygons)==spec[name]['triangles']
print('PASS')
