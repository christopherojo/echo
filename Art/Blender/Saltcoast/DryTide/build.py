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
begin()
box((0,0,-.58),(6,8,1),'sand')
box((0,0,-.08),(5.8,7.8,.1),'turquoise')
for i in [-1,1]:
 box((i*2.85,0,.08),(.3,8,.26),'chalk')
 box((0,i*3.85,.08),(5.4,.3,.26),'lime')
for j in range(38):
 x=rng.uniform(-2.5,2.5);y=rng.uniform(-3.6,3.6)
 box((x,y,-.02),(rng.uniform(.1,.83),.045,.02),'foam',0)
end('Brine')
begin()
box((0,0,-.55),(6,8,1.1),'chalk')
for j in range(5):
 x=rng.uniform(-1.9,1.9);y=rng.uniform(-2.9,2.9)
 pole(x,y,0,rng.uniform(.5,1.33),1,'pearl',.15,7)
for j in range(40):
 ball((rng.uniform(-2.8,2.8),rng.uniform(-3.8,3.8),.025),(.19,.15,.1),'lime')
end('Salt')
begin()
box((0,0,-.6),(6,8,1.2),'sand')
for i in range(14):
 box((rng.uniform(-2,2),rng.uniform(-3,3),.015),(.8,.12,.03),'chalk',.01,rz(i))
for x in [-2,2]:
 pole(x,0,0,2.2,.12,'wood')
 pole(x,0,1.15,.19,.14,'turquoise')
 for i in range(3):pole(x,0,1.74+.09*i,.075,.13,'sand')
end('Strand')
begin()
for j in range(48):
 y=(j-23.5)*.16
 h=.96+.16*sin(j*.42)+.06*cos(j*1.83)
 for k in range(5):
  t=k/4
  ball((-.86*(1-t)**2,y,h*t*.87),(.29,.18,.25),'river' if k<2 else 'water')
 ball((.11,y,h),(.2,.17,.16),'foam',2)
 if j%2:ball((.3+rng.random()*.39,y,h+.27*rng.random()),(.065,.058,.083),'pearl')
finish('RecalledTide','crest at centre')
for n,o in items.items():
 o.data.transform(turn);export([o],root/'FBX'/(o.name+'.fbx'));o.data.transform(turn.inverted())
placements=[]
def put(n,x,y,z=.75,a=0):
 o=bpy.data.objects.new('TL_'+n,items[n].data);demo.objects.link(o)
 o.location=(x,y,z);o.rotation_euler.z=a
 placements.append(dict(module='TL_'+n,position=[x,z,y],yaw=-math.degrees(a)))
for sign in (-1,1):
 for i in range(4):
  for j in range(-1,3):
   name='Strand' if (sign,i,j)==(1,0,0) else ('Salt' if (i+j)%3==1 else 'Brine')
   put(name,12+sign*(6.49+6*i),379.5+j*8,.19-.47*i)
bpy.ops.import_scene.fbx(filepath=str(root.parent/'Market'/'FBX'/'QM_Skiff.fbx'))
boat=bpy.context.selected_objects[0]
for c in list(boat.users_collection):c.objects.unlink(boat)
demo.objects.link(boat)
boat.location=(18.45,379.5,.95);boat.rotation_mode='QUATERNION';boat.rotation_quaternion=(rz(.22)@ry(.28)@rx(.04)).to_quaternion()@boat.rotation_quaternion
placements.append(dict(module='QM_Skiff',position=[18.45,.95,379.5],blender_delta_rotation=[.04,.28,.22]))
bpy.context.view_layer.update()
for o in demo.objects:o.matrix_world=turn@o.matrix_world
bpy.context.view_layer.update();export(demo.objects,root/'DryTide.fbx')
for o in demo.objects:o.matrix_world=turn.inverted()@o.matrix_world
bpy.context.view_layer.update()
(root/'modules.json').write_text(json.dumps(dict(unity=placements,modules=spec,palette=palette),indent=2))
with bpy.data.libraries.load(str(root.parent/'Upper'/'Upper.blend')) as (src,dst):
 dst.collections=['01   Tide Lock']
sc.collection.children.link(dst.collections[0])
kit.hide_render=kit.hide_viewport=True
sc.world=bpy.data.worlds.new('Mist');sc.world.color=(.52,.42,.72)
sun=bpy.data.objects.new('Sun',bpy.data.lights.new('Sun','SUN'));studio.objects.link(sun)
sun.rotation_euler=(.64,-.62,-.5);sun.data.energy=3.4;sun.data.angle=.15;sun.data.color=(1,.83,.64)
sc.render.engine='CYCLES';sc.cycles.samples=3;sc.cycles.max_bounces=2;sc.cycles.use_denoising=True
sc.render.resolution_x=1440;sc.render.resolution_y=810;sc.render.resolution_percentage=100
sc.render.resolution_percentage=65
sc.render.fps=30;sc.frame_start=1;sc.frame_end=91
wave=bpy.data.objects.new('Surge',items['RecalledTide'].data);demo.objects.link(wave)
for f,x,h in [(1,8,.01),(19,8,1),(25,9,1),(43,12,1),(61,15,1),(67,16,1),(79,16,.01),(91,16,.01)]:
 wave.location=(x,379.5,.75);wave.scale.z=h
 for path in ('location','scale'):wave.keyframe_insert(data_path=path,frame=f)
wave.animation_data.action.name='DryTideSweep'
for curve in wave.animation_data.action.fcurves:
 for point in curve.keyframe_points:point.interpolation='LINEAR'
for f in [1,25,43,61,91]:
 sc.frame_set(f)
 assert abs(wave.location.x-{1:8,25:9,43:12,61:15,91:16}[f])<.01
for name,pos,aim,f in [('Before',(11,370,6),(13,380,1),1),('Sweep',(11,370,6),(13,380,1),43),('After',(11,370,6),(13,380,1),91)]:
 sc.frame_set(f)
 cam=bpy.data.objects.new(name,bpy.data.cameras.new(name));studio.objects.link(cam)
 cam.location=pos;cam.data.lens=27;cam.rotation_euler=(V(aim)-V(pos)).to_track_quat('-Z','Y').to_euler()
 sc.camera=cam;sc.render.filepath=str(root/(name+'.png'))
 bpy.ops.render.render(write_still=True)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'DryTide.blend'),compress=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
for name in items:
 bpy.ops.import_scene.fbx(filepath=str(root/'FBX'/('TL_'+name+'.fbx')))
 o=bpy.context.selected_objects[0]
 assert len(o.data.polygons)==spec[name]['triangles'],name
 bpy.data.objects.remove(o,do_unlink=True)
bpy.ops.import_scene.fbx(filepath=str(root/'DryTide.fbx'))
assert len(bpy.context.selected_objects)==len(placements)
print('PASS',len(items),len(placements))
