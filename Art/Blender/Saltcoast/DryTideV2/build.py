"""Echo / Saltcoast Dry Tide. Run in Blender 4.2 background mode. All dimensions in metres."""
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
# Local mesh + 4 cyclic blend shapes. Preserve hit timing independently of deformation.
sc.render.fps=30;sc.frame_start=1;sc.frame_end=91
begin()
profile=[(-1.98,.016),(-1.25,.094),(-.8,.22),(-.47,.51),(-.24,.92),(-.045,1.18),(.17,1.22),(.32,1.06),(.36,.86),(.23,.95),(.07,.94),(-.04,.76),(-.04,.46),(.09,.22),(.42,.035),(.55,.015)]
def section(i):
 y=(i/64-.5)*7.94
 return [(x+.083*sin(3*y)*z,y,z*(.87+.11*sin(y*3)+.07*sin(y*5.2))) for x,z in profile]
for i in range(64):
 a=section(i);c=section(i+1)
 for j in range(len(a)-1):
  part([a[j],a[j+1],c[j+1],c[j]],[(0,1,2,3)],['foam','river','turquoise','water','ice','foam','pearl','foam','ice','water','turquoise','river','water','ice','foam'][j])
for i in range(95):
 y=rng.uniform(-3.9,3.9)
 x,z=section(round((y/7.94+.5)*64))[6][::2]
 r=rng.uniform(.03,.105)
 ball((x,y,z),(.13,.14,r),'foam')
 ball((x+rng.uniform(.05,.31),y,z+rng.uniform(.08,.44)),(r*.43,r*.52,r*.83),'pearl')
 ball((rng.uniform(-1.8,-.62),y,.067),(.21,.036,.038),'foam')
finish('Breaker','centre of leading edge')
o=items['Breaker'];kit.objects.unlink(o);demo.objects.link(o)
o.shape_key_add(name='Basis')
for k in range(4):
 key=o.shape_key_add(name='Break'+str(k))
 for p in key.data:
  x,y,z=p.co;phase=2.3*y-k*pi/2
  p.co.x+=.145*sin(phase)*z
  p.co.z+=.17*cos(phase)*z
  if z>1.2:p.co.x+=.15*cos(phase)
 for i in range(17):
  key.value=float(i%4==k);key.keyframe_insert(data_path='value',frame=1+6*i)
# Use Blender's standard FBX axis conversion for animated blend shapes.
bpy.ops.object.select_all(action='DESELECT');o.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(root/'Breaker.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',use_mesh_modifiers=False,bake_anim=True,bake_anim_use_all_actions=False,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0)
for f,x,h in [(1,8,.001),(19,8,1),(25,9,1),(43,12,1),(61,15,1),(67,16,1),(79,16,.001),(91,16,.001)]:
 o.location=(x,379.5,.75);o.scale.z=h
 for path in ('location','scale'):o.keyframe_insert(data_path=path,frame=f)
for curve in o.animation_data.action.fcurves:
 for pt in curve.keyframe_points:pt.interpolation='LINEAR'
# Branching warning stripes on two walls and across the floor.
begin()
for j in (-1,1):
 box((0,3.86*j,.019),(6,.073,.035),'vein')
 for x in (-2.65,-1.35,0,1.35,2.65):
  for k in (-1,1):rod((x,3.55*j,.03),(x-.18,3.55*j+.17*k,.03),.03,'vein')
finish('Warning','centre of crossing')
w=items['Warning'];kit.objects.unlink(w);demo.objects.link(w);w.location=(12,379.5,.75)
for f,v in [(1,.001),(9,1),(16,.63),(21,1),(27,.001),(91,.001)]:
 w.scale.x=v;w.keyframe_insert(data_path='scale',frame=f)
with bpy.data.libraries.load(str(root.parent/'DryTide'/'DryTide.blend')) as (src,dst):
 dst.collections=[n for n in src.collections if n.startswith('01')]
for c in dst.collections:
 sc.collection.children.link(c)
 for obj in c.objects:
  if obj.name.startswith('Surge'):obj.hide_render=obj.hide_viewport=True
sc.world=bpy.data.worlds.new('Mist');sc.world.color=(.52,.42,.72)
sun=bpy.data.objects.new('Sun',bpy.data.lights.new('Sun','SUN'));studio.objects.link(sun)
sun.rotation_euler=(.64,-.62,-.5);sun.data.energy=3.4;sun.data.angle=.15;sun.data.color=(1,.83,.64)
sc.render.engine='CYCLES';sc.cycles.samples=3;sc.cycles.max_bounces=1;sc.cycles.use_denoising=True
cam=bpy.data.objects.new('Lane',bpy.data.cameras.new('Lane'));studio.objects.link(cam)
cam.location=(9,371,5.9);cam.data.lens=30;cam.rotation_euler=(V((12,379.5,1.3))-cam.location).to_track_quat('-Z','Y').to_euler()
sc.camera=cam;sc.render.resolution_x=960;sc.render.resolution_y=540
for f in (13,43,57):
 sc.frame_set(f);sc.render.filepath=str(root/f'Lane{f}.png');bpy.ops.render.render(write_still=True)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Breaker.blend'),compress=True)
sc.render.resolution_percentage=50;sc.cycles.samples=1;sc.render.image_settings.file_format='FFMPEG';sc.render.ffmpeg.format='MPEG4';sc.render.ffmpeg.codec='H264';sc.render.filepath=str(root/'Sweep.mp4')
bpy.ops.render.render(animation=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(root/'Breaker.fbx'),anim_offset=1)
mesh=bpy.context.selected_objects[0].data
assert len(mesh.shape_keys.key_blocks)==5
samples=[]
for f in [1,7,13,19,25]:
 bpy.context.scene.frame_set(f)
 samples.append([round(k.value,3) for k in mesh.shape_keys.key_blocks[1:]])
print('REIMPORT',samples)
assert len(set(map(tuple,samples)))>=4
(root/'check.json').write_text(json.dumps(samples))
