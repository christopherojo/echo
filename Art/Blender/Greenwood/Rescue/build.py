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
 m=bpy.data.materials.new('GR_'+name)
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
 me=bpy.data.meshes.new('GR_'+name)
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
# Greenwood: an interrupted log elevator; Blender Y is travel Z.
begin()
for s in (-1,1):
 x=.884*s
 pole(x,0,-4.45,8.55,.122,'wood')
 for z in (-3,-1,.07,2.77,3.25,3.83):
  pole(x,0,z,.126,.145,'bronze' if z>1 else 'bark')
 rod((x,0,2.7),(x*.22,0,3.67),.1,'oak')
 box((x,0,4.1),(.32,2.84,.24),'oak')
 for y in (-1,1):
  rod((x,0,3.25),(x,1.08*y,4.09),.082,'wood')
  box((s*.54,y*.94,4.43),(1.25,1.94,.19),'moss',.022,ry(s*.47))
  for j in range(5):
   box((s*.57,y*.94+.36*(j-2),4.54),(1.27,.30,.1),'meadow' if j%2 else 'moss',.024,ry(s*.47))
box((0,0,4.82),(.176,4,.14),'wood')
box((0,0,3.91),(2.06,.28,.2),'oak')
ring((0,-.58,4.31),.26,.038,'brass',rx(pi/2))
for j in (-1,1):rod((0,-.58,4.19),(.145*j,-.58,4.4),.033,'bright')
for s in [-1,1]:
 box((s*.884,1.06,3.62),(.16,.21,.84),'wood')
 box((s*.884,0,3.59),(.16,.21,.82),'wood')
for i in [-1,1]:
 rod((i*.844,.304,2.84),(i*.71,.304,2.49),.031,'sand')
 ball((i*.71,.304,2.41),(.119,.119,.162),'goldcloth',2)
 ring((i*.71,.304,2.352),.116,.015,'bronze')
 for j in range(11):
  x=i*(.884+.092*cos(j*1.7));y=-1.28+.104*sin(j*1.7)
  ball((x,y,4.21-j*.049),(.127,.127,.121),rng.choice(['leaf','bud','moss']))
end('Gantry')
begin()
rod((-1.08,0,0),(1.08,0,0),.089,'bronze')
for s in (-1,1):
 x=s*.59
 rod((x-.13,0,0),(x+.13,0,0),.292,'sand')
 for m in (-1,1):
  ring((x+m*.145,0,0),.305,.039,'bronze',ry(pi/2))
  for j in range(6):
   a=j*pi/3
   rod((x+m*.145,0,0),(x+m*.145,.3*sin(a),.3*cos(a)),.027,'brass')
for a in range(6):
 rod((0,0,0),(0,.39*sin(a*pi/3),.39*cos(a*pi/3)),.043,'brass')
ring((0,0,0),.39,.05,'bronze',ry(pi/2))
finish('Axle','pulley centre X')
begin()
for s in (-1,1):pole(s*.59,0,-1,1,.037,'sand')
finish('Cord','top, animate height')
begin()
for i in range(8):box((0,(i-3.5)*.22,-.09),(1.52,.213,.18),'oak')
for s in (-1,1):
 x=s*.667
 box((x,0,-.25),(.165,1.75,.16),'wood')
 for y in (-.769,.769):
  pole(x,y,0,.78,.068,'wood')
  pole(x,y,.67,.12,.083,'brass')
  rod((x,y,.69),(s*.59,-.04,2.01),.031,'sand')
 box((x,0,.61),(.1,1.64,.086),'oak')
box((0,.77,.61),(1.365,.1,.086),'oak')
box((0,-.04,2),(1.35,.122,.122),'wood')
for j in range(3):
 y=.33+j*.138
 rod((-.58,y,.1),(.59,y,.1),.085,'bark')
 rod((-.61,y,.1),(-.58,y,.1),.074,'plaster')
finish('Cradle','floor centre')
begin()
box((0,0,0),(1.29,.31,.64),'stone',.07)
for x in (-.58,.58):box((x,0,0),(.088,.36,.7),'bronze')
finish('Balance','weight centre')
begin()
for i in (-1,1):
 x=i*.134
 box((x,-.061,.081),(.186,.29,.16),'bark')
 rod((x,0,.108),(x*.7,0,.746),.089,'navy',.116)
pole(0,0,.619,.55,.271,'turquoise',.195)
pole(0,0,.77,.09,.264,'wood')
pole(0,0,1.08,.107,.222,'goldcloth')
ball((0,0,1.36),(.181,.162,.211),'skin',3)
ball((0,.021,1.456),(.193,.18,.163),'bark',2)
pole(0,0,1.469,.062,.262,'meadow')
pole(0,0,1.512,.152,.186,'moss',.051)
for x in [-.071,.071]:ball((x,-.151,1.364),(.017,.014,.022),'ink')
rod((-.202,0,1.113),(-.337,-.16,.71),.105,'turquoise',.068)
ball((-.337,-.16,.71),(.082,.08,.098),'skin')
# Headband, tool-apron, three brass clasps, sash tails and seed-cap trim.
pole(0,0,1.50,.035,.214,'goldcloth',.193)
box((0,-.251,.834),(.31,.04,.38),'wood')
box((0,-.269,.719),(.27,.045,.1),'oak')
for i in [-1,1]:
 rod((i*.064,-.26,.933),(i*.14,-.168,1.112),.028,'sand')
 ball((i*.10,-.274,.88),(.021,.02,.025),'brass')
 ball((i*.123,-.10,1.287),(.034,.037,.037),'bark')
for i in range(3):ball((-.079+i*.08,-.31,.72),(.017,.013,.016),'brass')
rod((.127,-.167,1.106),(.192,-.21,.983),.043,'goldcloth')
rod((.127,-.167,1.106),(.204,-.179,1.04),.036,'goldcloth')
finish('Miller','feet')
begin()
rod((0,0,0),(.151,0,.242),.101,'turquoise',.078)
rod((.151,0,.242),(.131,-.05,.471),.073,'skin',.06)
ball((.13,-.06,.501),(.081,.062,.104),'skin')
finish('Wave','shoulder')
begin()
for i in range(4):
 pole(.883*i,0,0,.84,.073,'oak')
 pole(.883*i,0,.7,.1,.084,'bronze')
box((1.33,0,.801),(2.74,.125,.109),'wood')
box((2.44,-.082,.66),(.52,.29,.408),'wood')
rod((2.44,-.32,.67),(2.44,-.15,.67),.138,'brass')
finish('BrakeRail','west end')
begin()
rod((0,0,0),(0,0,.49),.048,'brass')
ball((0,0,.53),(.106,.105,.109),'lime',2)
finish('Brake','lever axle')
for n,o in items.items():
 o.data.transform(turn);export([o],root/'FBX'/(o.name+'.fbx'));o.data.transform(turn.inverted())
placements=[]
def put(n,x,y,z=.75,a=0):
 o=bpy.data.objects.new('GR_'+n,items[n].data);demo.objects.link(o)
 o.location=(x,y,z);o.rotation_euler.z=a
 placements.append(dict(module='GR_'+n,position=[x,z,y],yaw=-math.degrees(a)))
def add(n,*args):
 put(n,*args)
 return demo.objects[-1]
X=8.99;Y=14.905
gantry=add('Gantry',X,Y+.25,0)
rail=add('BrakeRail',5,13.915,0)
lever=add('Brake',7.44,13.60,.67)
axle=add('Axle',X,Y+.25,3.39)
idler=add('Axle',X,Y+1.31,3.39)
carrier=add('Cradle',X,Y,-1.18)
worker=add('Miller',X-.065,Y-.155,-1.18)
hand=add('Wave',X+.137,Y-.155,-1.207)
balance=add('Balance',X,Y+1.6,2.47)
rope=add('Cord',X,Y-.04,3.39)
rear=add('Cord',X,Y+1.6,3.39)
bridge=add('Cord',X,Y+.25,3.68)
bridge.rotation_euler.x=pi/2;bridge.scale.z=1.06
sc.frame_start=1;sc.frame_end=151;sc.render.fps=30
def key(o,path,f,v):
 setattr(o,path,v);o.keyframe_insert(data_path=path,frame=f)
def ease(t):
 t=min(1,max(0,t));return t*t*(3-2*t)
motion=[]
for f in range(1,152):
 stuck=sin(tau*(f-1)/15)*.052 if f<=31 else 0
 y=-1.18+stuck+1.18*ease((f-44)/62)+.043*(ease((f-100)/6)-ease((f-106)/6))
 angle=(y+1.18)/.29
 counter=1.29-y
 walk=ease((f-116)/33)
 raise_arm=.42*sin((f-1)*pi/8)*(1-ease((f-28)/8))+2.95*ease((f-36)/15)-1.2*ease((f-110)/9)+1.2*walk
 key(lever,'rotation_euler',f,(0,-.79+1.58*ease((f-31)/13),0))
 for o in [axle,idler]:key(o,'rotation_euler',f,(-angle,0,0))
 key(carrier,'location',f,(X,Y,y))
 key(balance,'location',f,(X,Y+1.6,counter))
 key(rope,'scale',f,(1,1,3.39-y-2))
 key(rear,'scale',f,(1,1,3.39-counter-.32))
 loc=V((X-.065,Y-.155,y+.028*sin(pi*walk*4)**2))
 # Acknowledgement at the landing. Resident stays on board in the prototype.
 key(worker,'location',f,loc)
 key(hand,'location',f,loc+V((.202,0,1.113)))
 key(hand,'rotation_euler',f,(0,raise_arm,0))
 motion.append(dict(frame=f,lift=y,weight=counter,axle=-angle,brake=lever.rotation_euler.y))
 assert abs(3.39-rope.scale.z-(y+2))<1e-5 and abs(3.39-rear.scale.z-counter-.32)<1e-5
(root/'motion.json').write_text(json.dumps(motion,indent=1))
sc.frame_set(1)
for o in demo.objects:o.matrix_world=turn@o.matrix_world
bpy.context.view_layer.update()
# Export a static snapshot with world orientation detached from animation curves.
copies=[]
for o in demo.objects:
 c=bpy.data.objects.new('Static_'+o.name,o.data);sc.collection.objects.link(c)
 c.matrix_world=o.matrix_world.copy();copies.append(c)
bpy.context.view_layer.update()
export(copies,root/'Rescue.fbx')
for c in copies:bpy.data.objects.remove(c,do_unlink=True)
for o in demo.objects:o.matrix_world=turn.inverted()@o.matrix_world
sc.frame_set(1)
for ob,entry in zip(demo.objects,placements):
 entry.update(pivot_transform_blender=[list(row) for row in ob.matrix_world],name=ob.name)
(root/'modules.json').write_text(json.dumps(dict(unity=placements,modules=spec,palette=palette),indent=2))
# Source curves are in local Blender space. Bake separate animation aligned with the modular Unity layout.
clips=[]
for o in list(demo.objects):
 c=bpy.data.objects.new('Bake_'+o.name,o.data);sc.collection.objects.link(c)
 c.rotation_mode='QUATERNION'
 clips.append((o,c))
for f in range(1,152):
 sc.frame_set(f)
 for o,c in clips:
  loc,q,scale=(turn@o.matrix_world).decompose()
  if q.dot(c.rotation_quaternion)<0:q.negate()
  key(c,'location',f,loc);key(c,'rotation_quaternion',f,q);key(c,'scale',f,scale)
bpy.ops.object.select_all(action='DESELECT')
for o,c in clips:c.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(root/'RescueMotion.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',bake_anim=True,bake_anim_use_all_actions=False,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,use_triangles=True)
for o,c in clips:bpy.data.objects.remove(c,do_unlink=True)
sc.frame_set(1)
with bpy.data.libraries.load(str(root.parent/'Approach'/'Approach.blend')) as (src,dst):
 dst.collections=['01   Tide Lock']
sc.collection.children.link(dst.collections[0])
for o in dst.collections[0].objects:
 if o.name.startswith('GW_Rail') and (o.location-V((7,13.92,0))).length<.1:o.hide_viewport=o.hide_render=True
 if o.name.startswith('GW_Wheel'):
  for row in motion:key(o,'rotation_euler',row['frame'],(row['axle']*.15,0,pi/2))
bpy.context.view_layer.update()
for ob,entry in zip(demo.objects,placements):
 entry.update(pivot_transform_blender=[list(row) for row in ob.matrix_world],name=ob.name)
(root/'modules.json').write_text(json.dumps(dict(unity=placements,modules=spec,palette=palette),indent=2))
kit.hide_render=kit.hide_viewport=True
sc.world=bpy.data.worlds.new('Mist');sc.world.color=(.81,.84,.96);sc.view_settings.exposure=1.23
sun=bpy.data.objects.new('Sun',bpy.data.lights.new('Sun','SUN'));studio.objects.link(sun)
sun.rotation_euler=(.64,-.62,-.5);sun.data.energy=3.4;sun.data.angle=.15;sun.data.color=(1,.83,.64)
sc.render.engine='CYCLES';sc.cycles.samples=2;sc.cycles.max_bounces=2;sc.cycles.use_denoising=True
sc.render.resolution_x=1440;sc.render.resolution_y=810;sc.render.resolution_percentage=100
sc.render.resolution_percentage=54
for name,pos,aim,f in [('Stalled',(5,10,2.67),(8.6,15.2,-.25),11),('Pull',(11,10,2.38),(8.7,15,.88),82),('Dock',(8,8,3.51),(8.6,15.9,1.63),136),('Profile',(11,10,5),(8.5,15.5,.55),12)]:
 sc.frame_set(f)
 cam=bpy.data.objects.new(name,bpy.data.cameras.new(name));studio.objects.link(cam)
 cam.location=pos;cam.data.lens=25;cam.rotation_euler=(V(aim)-V(pos)).to_track_quat('-Z','Y').to_euler()
 sc.camera=cam;sc.render.filepath=str(root/(name+'.png'))
 bpy.ops.render.render(write_still=True)
sc.camera=bpy.data.objects['Stalled'];sc.frame_set(1)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Rescue.blend'),compress=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
for name in items:
 bpy.ops.import_scene.fbx(filepath=str(root/'FBX'/('GR_'+name+'.fbx')))
 o=bpy.context.selected_objects[0]
 assert len(o.data.polygons)==spec[name]['triangles'],name
 bpy.data.objects.remove(o,do_unlink=True)
bpy.ops.import_scene.fbx(filepath=str(root/'Rescue.fbx'))
assert len(bpy.context.selected_objects)==len(placements)
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene;sc.render.fps=30
bpy.ops.import_scene.fbx(filepath=str(root/'RescueMotion.fbx'),anim_offset=0)
assert len(bpy.context.selected_objects)==len(placements)
def baked(n):return next(o for o in sc.objects if o.name.startswith('Bake_GR_'+n))
lift=baked('Cradle');weight=baked('Balance');worker=baked('Miller')
start=int(lift.animation_data.action.frame_range[0])
for sample in motion:
 sc.frame_set(start+sample['frame']-1)
 assert abs(lift.matrix_world.translation.z-sample['lift'])<.001,(lift.matrix_world.translation,sample)
 assert abs(weight.matrix_world.translation.z-sample['weight'])<.001
 assert -.001<(worker.matrix_world.translation.z-lift.matrix_world.translation.z)<.03
assert len(bpy.data.actions)>0
assert abs(baked('Axle').animation_data.action.frame_range.length)>0
print('PASS',len(items),len(placements),'151 frames checked')
