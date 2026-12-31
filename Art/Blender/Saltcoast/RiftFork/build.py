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
for i in range(6):
 for j in range(5):
  x=i-2.5;y=j-2
  box((x,y,-.21),(.993,.99,.42),rng.choice(['lime','chalk','sand','pearl']))
  h=rng.uniform(.9,2.6)
  pole(x,y,-h-.3,h,.15,stone(),.78,6)
  if i in (0,5):
   box((x,y,-.003),(.12,.93,.022),'blue',.003)
   for k in range(5):ball((x+.36*(-1 if i==0 else 1),y+rng.uniform(-.4,.4),.03),(.16,.2,.12),rng.choice(['leaf','moss','bud']))
end('Fault')
begin()
for j in range(6):
 box((0,j*.5-1.25,j*.15-.19),(4,.5,.56),'chalk')
 box((0,j*.5-1.25,j*.15+.12),(4,.5,.06),'lime',.008)
end('Ascent')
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
begin()
box((0,0,-.47),(3.5,9,.89),'cool')
box((0,0,0),(3.3,9,.1),'river')
for x in [-1.8,1.8]:box((x,0,.14),(.33,9,.5),'chalk')
for j in range(27):
 x=j*.118-1.54
 h=rng.uniform(6,11)
 limb([(x,-4.23,.06),(x,-4.56,.01),(x,-4.84,-.23),(x,-5.17,-.94),(x,-5.64,-3),(x,-6,-h)],[.084,.088,.089,.093,.09,.03],rng.choice(['water','river','foam','turquoise']))
 for k in range(3):ball((x,-4.58+rng.uniform(-.18,.18),.05),(.12,.16,rng.uniform(.03,.14)),'foam')
end('Spill')
# Recovered drying racks, hoist, low skiff landing and broken cargo.
begin()
for j in range(8):
 box((0,(j-3.5)*.375,-.105),(4,.367,.21),'oak' if j%3 else 'wood')
for x in [-1.78,1.78]:
 box((x,0,-.31),(.28,3,.29),'bark')
 for y in [-1.32,1.32]:pole(x,y,-.21,.245,.11,'brass')
end('Deck')
begin()
for y in [-1.62,1.62]:
 pole(0,y,-.12,2.36,.11,'oak')
 pole(0,y,1.98,.29,.15,'brass')
for h in [.22,1.14]:
 box((0,0,h),(.94,3.34,.14),'wood')
 for x in [-.46,.46]:box((x,0,h+.13),(.12,3.4,.27),'oak')
 for j in range(14):
  ball((rng.uniform(-.21,.21),rng.uniform(-1.43,1.43),h+.19),(.25,.31,rng.uniform(.18,.37)),rng.choice(['pearl','ice','lime']))
for j in range(10):
 box((0,(j-4.5)*.36,2.02),(1.51,.36,.09),'blue' if j%2 else 'pearl',.015,ry(.18))
end('Rack')
begin()
for x in [-.45,.45]:
 pole(x,0,0,1.12,.14,'bark')
 pole(x,0,.91,.23,.16,'brass')
rod((-.64,0,.74),(.64,0,.74),.26,'oak')
for j in range(9):ring((j*.092-.37,0,.74),.266,.052,'sand',ry(pi/2))
ring((.67,0,.74),.58,.062,'brass',ry(pi/2))
for j in range(6):
 a=j*pi/3
 rod((.67,0,.74),(.67,.73*cos(a),.74+.73*sin(a)),.048,'oak')
end('Capstan')
begin()
pole(0,0,-4.5,8.34,.23,'bark')
for h in [0,.31,2.9,3.61]:pole(0,0,h,.13,.28,'brass')
rod((0,0,3),(2.35,0,3.48),.14,'oak')
rod((0,0,1.27),(2.13,0,3.32),.108,'wood')
rod((0,0,3.65),(2.35,0,3.49),.037,'sand')
rod((2.16,0,3.45),(2.16,0,2.38),.034,'sand')
ring((2.16,0,2.2),.22,.047,'brass',rx(pi/2))
for j in range(7):box((0,.05,2.89-j*.18),(.11,.58,.19),'blue' if j<5 else 'brass')
end('Hoist')
begin()
for j in range(28):
 x,y=rng.uniform(-.8,.8),rng.uniform(-.47,.47)
 rod((x,y,-.18),(x+rng.uniform(-.3,.3),y,.35+rng.uniform(0,.85)),.061,rng.choice(['moss','leaf','meadow']),.004)
end('Rush')
begin()
for i in range(12):
 x=rng.uniform(-.98,.98);y=rng.uniform(-.22,.22)
 z=rng.uniform(-1.65,-.37)
 limb([(x,y,.09),(x-.17,y-.14,-.32),(x+.15,y-.26,z)],[.048,.035,.012],'moss')
 for j in range(6):
  ball((x+rng.uniform(-.09,.09),y-.13,j*z/6),(.18,.13,.16),rng.choice(['moss','leaf','bud','bloom']))
end('Creeper')
for n,o in items.items():
 o.data.transform(turn);export([o],root/'FBX'/(o.name+'.fbx'));o.data.transform(turn.inverted())
placements=[]
def put(n,x,y,z=.75,a=0):
 o=bpy.data.objects.new('TL_'+n,items[n].data);demo.objects.link(o)
 o.location=(x,y,z);o.rotation_euler.z=a
 placements.append(dict(module='TL_'+n,position=[x,z,y],yaw=-math.degrees(a)))
put('Fault',0,0,0)
put('Fault',.8,6.25,-.35)
put('Fault',.8,14.25,.55)
put('Arch',.8,15,.55)
for sign in [-1,1]:
 x=.8+sign*9
 put('Fault',x,6.25,.55 if sign==1 else -.35)
 put('Fault',x,14.25,.55)
 put('Ascent' if sign==1 else 'Deck',.8+sign*4.5,6.25,-.35,-pi/2*sign)
 put('Deck',.8+sign*4.5,14.25,.55,-pi/2*sign)
 put('Deck' if sign==1 else 'Ascent',x,10.25,.55 if sign==1 else -.35)
 put('Rack',x+sign*2.35,14.15,.55)
 put('Spill',x+sign*5.2,10.25,-.58 if sign==1 else -.8)
 put('Hoist',.8+sign*2.53,11.97,.55,pi if sign==1 else 0)
 put('Capstan',.8+sign*1.97,13.23,.55,pi if sign==-1 else 0)
put('Rack',12.1,6.25,.55)
for dx,dy in [(-10.81,4.53),(-10.6,7),(-6.3,8.32),(-9.4,4.2)]:put('Rush',dx,dy,-.35)
put('Spill',.8,9.8,-3.15)
for x,z,h in [(-9.8,3.77,-.35),(-6.7,3.77,-.35),(11.4,3.77,.55),(-1,3.77,-.35),(2.65,3.77,-.35),(8.53,11.77,.55),(-9.8,11.77,.55)]:
 put('Creeper',x,z,h)
for side in (-1,1):
 for j in range(4):
  put('Arch',side*18,7*j+1,-3+j,pi/2)
  put('Fault',side*18,7*j+1,-3+j,pi/2)
bpy.context.view_layer.update()
for o in demo.objects:o.matrix_world=turn@o.matrix_world
bpy.context.view_layer.update();export(demo.objects,root/'RiftFork.fbx')
for o in demo.objects:o.matrix_world=turn.inverted()@o.matrix_world
bpy.context.view_layer.update()
(root/'modules.json').write_text(json.dumps(dict(unity=placements,modules=spec,palette=palette),indent=2))
kit.hide_render=kit.hide_viewport=True
bridge=bpy.data.objects.new('ReturnStair',items['Ascent'].data);demo.objects.link(bridge)
sc.render.fps=30
keys=[(1,-3.81),(10,-3.81),(37,-.29),(42,-.35)]
for f,h in keys:
 bridge.location=(.8,10.25,h);bridge.keyframe_insert('location',frame=f)
(root/'lift.json').write_text(json.dumps(dict(module='TL_Ascent',x=.8,z=10.25,frameHeight=keys)))
sc.frame_set(1)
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
 guard.location=((-.43,6.4,-.32),(2.13,6.4,-.32))[i]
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
sc.world.color=(.29,.37,.62)
for name,pos,aim,f in [('Fork',(.8,-9,19),(.8,9,0),1),('West',(-9,-3,7),(-8,8,0),1),('East',(8,-4,7),(9,8,.4),1),('Return',(.8,-2,8),(.8,11,0),42)]:
 sc.frame_set(f)
 cam=bpy.data.objects.new(name,bpy.data.cameras.new(name));studio.objects.link(cam)
 cam.location=pos;cam.data.lens=27;cam.rotation_euler=(V(aim)-V(pos)).to_track_quat('-Z','Y').to_euler()
 sc.camera=cam;sc.render.filepath=str(root/(name+'.png'))
 bpy.ops.render.render(write_still=True)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'RiftFork.blend'),compress=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
for name in items:
 bpy.ops.import_scene.fbx(filepath=str(root/'FBX'/('TL_'+name+'.fbx')))
 o=bpy.context.selected_objects[0]
 assert len(o.data.polygons)==spec[name]['triangles'],name
 bpy.data.objects.remove(o,do_unlink=True)
bpy.ops.import_scene.fbx(filepath=str(root/'RiftFork.fbx'))
assert len(bpy.context.selected_objects)==len(placements)
print('PASS',len(items),len(placements))
