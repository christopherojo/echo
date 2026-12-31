"""Echo / Forgotten Village. Run in Blender 4.2 background mode. All dimensions in metres."""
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
palette=dict(blue="47799b",lime="f4d8ac",red="ad5541",dawn='ffd785',ice='9ce8ed',violet='d6a1ff',meadow='899059',goldcloth='d6923a',cliff='615678',pearl='efe2cd',ink='48384c',lilac='a480c5',mist='dac0ee',faint='b7a6d6',ghost='c697ff',water='93dafa',tile='735168',plaster='d6a77f',chalk='c3ada4',stone='a08c92',pale='ac9898',cool='908293',ash='908481',joint='716769',
 brass='dca956',bright='ffe097',bronze='905a33',oak='935e40',wood='744636',bark='4c3330',
 moss='84904b',leaf='b1b94e',pear='ead069',bud='c4677c',bloom='ed939e',petal='ffc7be',
 root='412d45',vein='d3a1ff',river='4e969c',foam='bde0d9')
mats={}
for name,h in palette.items():
 m=bpy.data.materials.new('FV_'+name)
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
demo=col('01   Market')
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
 me=bpy.data.meshes.new('FV_'+name)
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
def fruit(p):
 x,y,z=p
 ball(p,(.095,.095,.105),'pear',2);ball((x,y,z+.081),(.068,.067,.095),'pear')
 rod((x,y,z+.14),(x+.034,y,z+.21),.013,'wood',n=5)
 ball((x-.04,y,z+.18),(.067,.045,.025),'moss')
def tub(x,y,z,r,h):
 for i in range(12):
  t=i*pi/6
  box((x+r*cos(t),y+r*sin(t),z+h/2),(.055,.51*r,h),'oak' if i%2 else 'wood',.007,rz(t))
 for u in [.09,.86]:rim(x,y,z+h*u,r+.041,.045,'bronze')
 pole(x,y,z,.04,r,'wood')
def lantern(x,y,z):
 pole(x,y,z,.08,.18,'bronze',.15,6);pole(x,y,z+.08,.31,.127,'bright',n=6)
 pole(x,y,z+.39,.15,.2,'bronze',.055,6)
 for i in range(3):pole(x+.14*cos(i*tau/3),y+.14*sin(i*tau/3),z+.04,.38,.016,'wood')
 ring((x,y,z+.57),.074,.014,'brass',rx(pi/2),10)
def wheel(x,y,z):
 ring((x,y,z),.46,.056,'wood',ry(pi/2))
 for i in range(8):
  t=i*pi/4;rod((x,y,z),(x,y+.46*cos(t),z+.46*sin(t)),.036,'oak',n=5)
 rod((x-.12,y,z),(x+.12,y,z),.114,'bronze')
# 6 m house, removable front and roof
begin()
for s in [-1,1]:
 box((2.88*s,3,1.57),(.24,6,3.14),'lime')
 for y in [.15,3,5.85]:box((2.99*s,y,1.58),(.16,.2,3.16),'wood')
box((0,5.88,1.57),(5.6,.24,3.14),'lime')
for i in range(16):box((0,.26+.35*i,.015),(5.52,.342,.048),'oak' if i%3 else 'wood',.009)
end('Shell')
begin()
for s in [-1,1]:
 box((s*2,0,1.55),(2,.28,3.1),'lime')
 for i in range(4):box((s*(1.23+.51*i),-.08,.22),(.49,.38,.44),stone())
 box((s*2,-.16,1.65),(.9,.09,1.28),'ink')
 for j in [-1,1]:
  for i in range(3):box((2*s+j*(.49+.13*i),-.24,1.65),(.126,.14,1.32),'blue')
  box((2*s,-.23,1.65+j*.69),(1.12,.24,.12),'oak')
 for h in [1.48,1.9]:box((2*s,-.225,h),(.9,.06,.054),'wood')
 box((2*s,-.225,1.65),(.062,.06,1.31),'wood')
 for h in range(5):box((s*1.07,-.13,.185+h*.37),(.31,.37,.36),'chalk')
box((0,0,2.98),(2.1,.23,.29),'lime')
for i in range(13):
 t=(i+.5)*pi/13
 box((1.065*cos(t),-.09,1.85+1.065*sin(t)),(.32,.44,.254),'chalk',.014,ry(-t))
 x=cos(t);z=1.85+sin(t)
 if z<2.94:box((x,0,(z+2.94)/2),(.23,.22,2.94-z),'lime')
lantern(1.18,-.51,2.04)
end('BlueArch')
begin()
for y in [0,6]:
 prism(*[[(-3,v,3),(3,v,3),(0,v,5.12)] for v in [y-.12,y+.12]],'lime')
 box((0,y-.14,3.13),(6.22,.23,.21),'wood')
 for s in [-1,1]:rod((0,y-.15,5.13),(s*3.31,y-.15,2.88),.13,'wood')
for s in [-1,1]:
 for i in range(10):
  for j in range(13):
   x=(i+.5)*.329
   box((x*s,j*.52-.15,5.3-x*.68),(.445,.51,.133),rng.choice(['red','red','tile','plaster']),.024,ry(s*.597))
box((1.9,4.6,4.51),(.69,.65,2.34),'chalk')
box((1.9,4.6,5.68),(.8,.8,.22),'stone')
end('Roof')
begin()
for s in [-1,1]:
 for j in range(5 if s<0 else 3):
  for i in range(6-j):box((s*2.85,.33+i*.64,.24+j*.48),(.38,.61,.45),stone())
 for i in range(3):box((s*(2.65-.63*i),0,.25),(.61,.4,.5),stone())
end('Remains')
begin()
for i in range(9):
 x=i*.32-1.28
 box((x,0,.61),(.21,.11,1.22),'oak')
 pole(x,0,1.22,.23,.14,'oak',.004,4)
for h in [.32,.89]:box((0,.085,h),(2.86,.12,.13),'wood')
end('Picket')
begin()
tub(0,0,0,.42,.51)
for i in range(13):
 t=i*2.4;r=.32 if i<9 else .14
 fruit((r*cos(t),r*sin(t),.58 if i<9 else .724))
end('Pears')
begin()
box((0,0,.32),(1.85,.65,.64),'chalk')
for i in range(22):
 x=rng.uniform(-.82,.82);y=rng.uniform(-.24,.24);z=rng.uniform(.78,1.19)
 rod((x,y,.59),(x,y,z),.024,'moss')
 ball((x,y,z-.12),(.138,.104,.12),'leaf')
 for j in range(5):ball((x+.074*cos(j*1.257),y+.074*sin(j*1.257),z),(.068,)*3,'petal' if i%2 else 'bloom')
 ball((x,y,z+.039),(.052,)*3,'pear')
end('Roses')
begin()
for s in [-1,1]:
 wheel(s*.79,0,.53)
 box((s*.58,-.72,.65),(.11,3.2,.11),'wood')
 for j in range(2):box((s*.68,0,.84+j*.21),(.1,1.62,.19),'oak')
box((0,0,.71),(1.42,1.66,.12),'wood')
box((0,.76,.968),(1.41,.1,.45),'oak')
for j in range(4):ball((.14*(-1)**j,.32-j*.2,.97),(.43,.23,.26),'pearl')
end('Handcart')
def table(w,d,h):
 box((0,0,h-.065),(w,d,.13),'oak')
 for s in [-1,1]:
  for t in [-1,1]:box((s*(w/2-.12),t*(d/2-.12),h*.5),(.13,.13,h),'wood')
begin()
table(2.4,.88,.84)
for i in range(4):
 for j in range(2):fruit((-.98+i*.22,-.18+j*.23,.948))
tub(.83,0,.84,.232,.24)
end('Counter')
begin();table(2.4,.88,.88);ball((0,0,.897),(.4,.23,.04),'pearl');end('Dough')
begin()
table(2.34,1.36,.82)
for x in [-.72,.72]:
 for y in [-.39,.39]:
  pole(x,y,.82,.045,.208,'pearl',.24)
  ring((x,y,.87),.195,.012,'blue')
  pole(x+.32,y,.82,.17,.078,'bronze',.09)
for i in range(3):
 pole(0,i*.24-.24,.82,.38,.05,'pearl')
 ball((0,i*.24-.24,1.26),(.04,.04,.09),'bright')
end('Supper')
begin()
box((0,0,1.02),(2.23,.78,2.04),'plaster')
box((0,-.41,.68),(1.35,.07,1.25),'ink')
for s in [-1,1]:box((.78*s,-.5,.77),(.24,.35,1.54),'stone')
box((0,-.49,1.54),(2.49,.59,.19),'oak')
for i in range(5):rod((-.56,-.55,.12+i*.13),(.56,-.55,.12+i*.13),.077,'wood')
for x in [-.75,0,.75]:pole(x,-.51,1.64,.26,.18,'blue',.14)
end('Hearth')
begin()
for j in range(8):box((0,-.35+j*.34,2.71+.09*j),(2.96,.37,.1),'goldcloth' if j%3 else 'dawn',.012,rx(.26))
for s in [-1,1]:pole(s*1.38,-.35,0,2.78,.06,'wood')
for i in range(12):box((-1.32+i*.24,-.41,2.63),(.232,.068,.25+.08*sin(i)),'goldcloth')
end('Awning')
for n,o in items.items():
 o.data.transform(turn)
 export([o],root/'FBX'/(o.name+'.fbx'))
 o.data.transform(turn.inverted())
# Link the existing kits, preserving palette keys and local mesh pivots.
lib={'FV_'+n:o for n,o in items.items()}
for source,prefix,names in [
 ('Awakening/Awakening.blend','AW_','Flagstone1 Flagstone2 Flagstone3 PearTree PearBloom Grass WallBreak Petals'), ('FracturedBridge/FracturedBridge.blend','FB_','GrassBank Cliff Daisies')]:
 with bpy.data.libraries.load(str(root.parent/source)) as (src,dst):
  wanted=[prefix+n for n in names.split()]
  assert set(wanted)<=set(src.objects)
  dst.objects=wanted[:]
 for name,o in zip(wanted,dst.objects):lib[name]=o
layer=demo
placements=[]
def put(key,x,y,z=0,a=0):
 o=bpy.data.objects.new(key,lib[key].data)
 layer.objects.link(o);o.location=(x,y,z);o.rotation_euler.z=a
 placements.append(dict(section=layer.name,module=key,position=[round(x,3),round(z,3),round(y,3)],yaw=round(-math.degrees(a),3)))
 return o
def floor(x,y):put('AW_Flagstone'+str(rng.randint(1,3)),x,y,0,rng.randrange(4)*pi/2)
for y in range(121,152,2):
 for x in range(4,23,2):floor(x,y)
 for s in [-1,1]:
  x=13+s*10.6
  put('FB_GrassBank',x,y,-.1);put('FB_Cliff',x,y,-.35)
  put('FB_Daisies',x,y)
  put('AW_Grass',13+s*4.63,y,0,pi/2)
  if y%4==1:put('AW_Petals',13+s*3.76,y)
for s,y in [(-1,125),(1,125),(-1,133),(1,137),(-1,141),(1,145)]:
 x=13+s*5.6;a=-s*pi/2
 if y==141:
  put('FV_Remains',x,y,0,a);put('FV_Roof',x,y,.58,a)
 else:
  for n in ['Shell','BlueArch','Roof']:put('FV_'+n,x,y,0,a)
 for j in [-2,2]:put('FV_Roses',x-s*.56,y+j,0,a)
for s,y in [(-1,127),(-1,130.1),(1,129)]:
 a=-s*pi/2
 put('FV_Awning',13+3.89*s,y,0,a)
 put('FV_Dough' if s>0 else 'FV_Counter',13+4.04*s,y,0,a)
 put('FV_Pears',13+3.83*s,y-1.29)
for x in [6.36,9.24,16.76,19.64]:put('FV_Picket',x,148)
for x in [10.35,15.65]:
 put('FV_Pears',x,147.29);put('FV_Pears',x,146.43)
for x,y in [(5,146),(20,131.7),(5,121),(21,149)]:
 for k in ['PearTree','PearBloom']:put('AW_'+k,x,y)
put('FV_Handcart',9.07,124,0,-.21)
put('FV_Supper',22,137,.04,-pi/2)
put('FV_Hearth',23.94,137,.04,-pi/2)
put('FV_Roses',17.38,141,0,-pi/2)
put('FV_Counter',9.15,137,0,pi/2)
for group,name in [(demo,'Village')]:
 bpy.context.view_layer.update()
 for o in group.objects:o.matrix_world=turn@o.matrix_world
 bpy.context.view_layer.update()
 export(group.objects,root/(name+'.fbx'))
 for o in group.objects:o.matrix_world=turn.inverted()@o.matrix_world
 bpy.context.view_layer.update()
(root/'modules.json').write_text(json.dumps(dict(modules=spec,palette=palette,unity=placements),indent=2))
kit.hide_render=kit.hide_viewport=True
# One skinned mesh per actor. Give each rigid sculpted section its own pivot.
actors=col('04   Residents and wildlife')
actor_data={}
units={}
sc.render.fps=30
sc.frame_end=121
(root/'Actors').mkdir(exist_ok=True)
def start():
 global bones,weights
 begin();bones={};weights=bm.verts.layers.int.new('binding')
def bone(name,p,parent=None):
 bones[name]=(p,parent)
 for v in bm.verts:
  if not v[weights]:v[weights]=len(bones)
def bind(name,clip,duration,pose,scale=1):
 global bm
 bm.verts.index_update()
 groups={key:[] for key in bones}
 keys=list(bones)
 for v in bm.verts:
  assert v[weights]>0
  groups[keys[v[weights]-1]].append(v.index)
  v.co*=scale
 finish(name,'actor origin')
 body=items.pop(name);kit.objects.unlink(body);actors.objects.link(body)
 rig=bpy.data.objects.new(name,bpy.data.armatures.new(name+'Rig'));actors.objects.link(rig)
 bpy.context.view_layer.objects.active=rig
 bpy.ops.object.mode_set(mode='EDIT')
 for key,(p,parent) in bones.items():
  b=rig.data.edit_bones.new(key);b.head=V(p)*scale;b.tail=b.head+V((0,0,.13))
  if parent:b.parent=rig.data.edit_bones[parent]
 bpy.ops.object.mode_set(mode='OBJECT')
 for key,indices in groups.items():
  if indices:body.vertex_groups.new(name=key).add(indices,1,'REPLACE')
 mod=body.modifiers.new('Pose','ARMATURE');mod.object=rig;body.parent=rig
 rig.animation_data_create();act=bpy.data.actions.new(name+'_'+clip);rig.animation_data.action=act
 for j in range(17):
  frame=1+round(j*duration/16)
  for key,b in rig.pose.bones.items():
   b.rotation_mode='XYZ';b.rotation_euler=(0,0,0);b.location=(0,0,0)
  pose(rig.pose.bones,j*tau/16)
  for b in rig.pose.bones:
   b.keyframe_insert('rotation_euler',frame=frame)
   b.keyframe_insert('location',frame=frame)
 for fc in act.fcurves:
  for k in fc.keyframe_points:k.interpolation='LINEAR'
 sc.frame_end=duration+1
 sc.frame_set(1)
 bpy.ops.object.select_all(action='DESELECT')
 body.select_set(True);rig.select_set(True)
 bpy.ops.export_scene.fbx(filepath=str(root/'Actors'/(name+'.fbx')),use_selection=True,object_types={'ARMATURE','MESH'},add_leaf_bones=False,axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_anim=True,bake_anim_use_all_actions=False,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0)
 actor_data[name]=dict(clip=act.name,frames=duration+1,fps=30,bones=len(bones),**spec.pop(name))
 for fc in act.fcurves:fc.modifiers.new('CYCLES')
 units[name]=(rig,body)
for ix,name in [(0,'PearSeller'),(2,'Baker'),(1,'Gardener'),(3,'Host'),(5,'Visitor')]:
 start()
 coat=['faint','ghost','mist','lilac','mist','ghost','lilac'][ix]
 bone('Root',(0,0,0))
 pole(0,0,.77,.52,.205,coat,.248,8)
 ball((0,0,1.29),(.261,.156,.123),coat,2)
 pole(0,0,1.28,.204,.087,'mist')
 pole(0,0,.59 if ix in [1,2,3] else .71,.34 if ix in [1,2,3] else .22,.302,coat,.202,10)
 rim(0,0,.918,.221,.071,'ink')
 if ix in [0,2,4]:
  box((0,-.219,.831),(.327,.047,.505),'pearl',.022,rx(-.18))
 if ix in [1,5,6]:
  pole(0,0,1.209,.204,.297,'lilac',.151)
  ball((-.116,-.183,1.28),(.065,.069,.065),'pearl')
 if ix==5:
  box((0,.237,1.07),(.423,.306,.592),'ink',.075)
  rod((-.31,.292,1.388),(.31,.292,1.388),.115,'mist')
 if ix==6:
  for j in range(3):
   for i in range(3-j):rod((-.27+.22*i+.11*j,.3+.153*j,.71),(-.16+.22*i+.11*j,.3+.153*j,1.56),.104,'lilac' if i else 'faint')
  for h in [.88,1.38]:box((0,.364,h),(.759,.44,.046),'ink')
 bone('Spine',(0,0,.868),'Root')
 ball((0,-.032,1.58),(.183,.164,.223),'mist',2)
 ball((0,-.175,1.546),(.04,.055,.051),'mist')
 ball((0,.024,1.682),(.2,.185,.157),'lilac',2)
 for s in [-1,1]:ball((s*.159,-.001,1.586),(.047,.048,.067),'faint')
 if ix==0:
  pole(0,0,1.713,.036,.398,'pearl',.35);pole(0,0,1.735,.171,.223,'faint',.096)
 elif ix in [1,2]:
  ball((0,.18,1.671),(.118,.119,.142),'lilac',2)
  if ix==1:limb([(0,.163,1.64),(.044,.223,1.488),(.104,.25,1.312)],[.083,.061,.039],'mist')
 elif ix in [3,6]:
  rod((0,-.096,1.526),(0,-.135,1.305 if ix==3 else 1.39),.158,'pearl' if ix==3 else 'lilac',.047)
  if ix==6:pole(0,0,1.704,.174,.218,'ink',.132)
 elif ix==4:
  for s in [-1,1]:ball((s*.183,.039,1.704),(.098,.101,.089),'ghost')
 else:
  ball((0,.044,1.66),(.237,.195,.257),'ghost',2)
  pole(0,.081,1.84,.147,.149,'ghost',.014)
 bone('Head',(0,0,1.39),'Spine')
 for s in [-1,1]:
  tag='L' if s<0 else 'R'
  a=(s*.116,0,.81);k=(s*.13,-.02,.467);f=(s*.131,0,.122)
  rod(a,k,.105,'ink',.084);ball(k,(.081,)*3,'ink')
  bone('Thigh'+tag,a,'Root')
  rod(k,f,.086,'lilac',.057)
  ball((s*.13,-.053,.092),(.093,.161,.095),'ink',2)
  bone('Shin'+tag,k,'Thigh'+tag)
  reach=ix in [0,2,6] or ix==1 and s<0
  shoulder=(s*.243,0,1.29)
  elbow=(s*.312,-.163 if reach else -.015,1.044 if reach else .981)
  hand=(s*.239,-.426 if reach else -.117,1.028 if reach else .723)
  ball(shoulder,(.106,.114,.11),coat,2)
  rod(shoulder,elbow,.113,coat,.079)
  bone('Arm'+tag,shoulder,'Spine')
  rod(elbow,hand,.08,'faint',.051)
  ball(hand,(.068,.087,.081),'mist',2)
  if ix==0 and s==1:fruit((.23,-.51,1.09))
  if ix==1 and s==-1:
   pole(-.24,-.51,.85,.2,.106,'ghost')
   rod((-.24,-.51,.91),(-.24,-.81,1.08),.05,'mist',.029)
  if ix==2 and s<0:rod((-.24,-.44,.994),(.23,-.44,.994),.061,'pearl')
  if ix==3 and s<0:pole(-.24,-.19,.68,.14,.078,'pearl')
  bone('Fore'+tag,elbow,'Arm'+tag)
 def pose(p,t):
  u=(1-cos(t))*.5
  p['Head'].rotation_euler.x=.12+.15*u
  p['Head'].rotation_euler.y=.15*sin(t)
  p['Spine'].rotation_euler.x=.07+.14*u
  if ix==0:
   p['ForeR'].rotation_euler.x=.98*u
   p['ArmR'].rotation_euler.x=.28*u
   p['Spine'].rotation_euler.y=.29*sin(t)
  elif ix==1:
   p['ArmL'].rotation_euler.x=.38*u
   p['ForeL'].rotation_euler.x=-.67*u
   p['Spine'].rotation_euler.y=.25*sin(t)
  elif ix==2:
   for tag in 'LR':
    p['Arm'+tag].rotation_euler.x=.26*sin(3*t)
    p['Fore'+tag].rotation_euler.x=-.3*sin(3*t)
   p['Spine'].rotation_euler.x=.12+.067*sin(3*t)
  elif ix==3:
   p['ArmL'].rotation_euler.x=1.13*u
   p['ForeL'].rotation_euler.x=.41*u
   p['Spine'].rotation_euler.x=.35*u
  else:
   phase=t/pi
   p['Root'].location.z=2.68*min(1,phase/.75,max(0,(1.75-phase)/.75))
   p['Root'].rotation_euler.y=pi*(min(1,max(0,(phase-.75)*4))-min(1,max(0,(phase-1.75)*4)))
   for side,tag in [(-1,'L'),(1,'R')]:
    w=side*sin(4*t)
    p['Thigh'+tag].rotation_euler.x=.47*w
    p['Shin'+tag].rotation_euler.x=-.49*max(0,side*cos(4*t))
    p['Arm'+tag].rotation_euler.x=-.31*w
   p['Root'].location.y=.043*sin(4*t)**2
 bind(name,{0:'Offer',1:'Water',2:'Roll',3:'Toast',5:'Threshold'}[ix],{0:120,1:150,2:90,3:180,5:180}[ix],pose)
 x,y,h,a={0:(9.88,130.1,0,-pi/2),2:(16.14,129,0,pi/2),1:(16.55,141,0,pi/2),3:(20.79,137.73,.04,pi/2),5:(17.28,137,.045,pi/2)}[ix]
 rig=units[name][0];rig.location=(x,y,h);rig.rotation_euler.z=a
 actor_data[name].update(position=[x,h,y],yaw=-math.degrees(a))
(root/'actors.json').write_text(json.dumps(actor_data,indent=2))
sc.frame_end=181;sc.frame_set(38)
def ghost(key,color,alpha):
 m=bpy.data.materials.new(key);m.use_nodes=True
 n=m.node_tree.nodes;link=m.node_tree.links.new
 mix=n.new('ShaderNodeMixShader');mix.inputs[0].default_value=alpha
 e=n.new('ShaderNodeEmission');e.inputs[0].default_value=(*color,1);e.inputs[1].default_value=1.55
 link(n.new('ShaderNodeBsdfTransparent').outputs[0],mix.inputs[1]);link(e.outputs[0],mix.inputs[2]);link(mix.outputs[0],n['Material Output'].inputs[0])
 return m
for o in demo.objects:
 if o.name.startswith('FV_Roof') and o.location.z>.4:
  m=ghost('Memory',(.66,.39,1),.26)
  for sl in o.material_slots:sl.link='OBJECT';sl.material=m
for rig,body in units.values():
 for sl in body.material_slots:
  c=sl.material.diffuse_color
  sl.link='OBJECT';sl.material=ghost('Echo',(.07+c[0]*.65,.025+c[1]*.59,.24+c[2]*.75),.78)
sc.world=bpy.data.worlds.new('Mist');sc.world.color=(.52,.42,.72)
sun=bpy.data.objects.new('Sun',bpy.data.lights.new('Sun','SUN'));studio.objects.link(sun)
sun.rotation_euler=(.64,-.62,-.5);sun.data.energy=3.4;sun.data.angle=.15;sun.data.color=(1,.83,.64)
sc.render.engine='CYCLES';sc.cycles.samples=4;sc.cycles.max_bounces=2;sc.cycles.use_denoising=True
sc.render.resolution_x=1440;sc.render.resolution_y=810;sc.render.resolution_percentage=100
for name,pos,aim in [('Stalls',(13,124.8,3.6),(13,130,1)),('Market',(13,120,7.8),(13,132,0)),('Cottage',(15,132,7),(21,137,.7)),('Overview',(13,118,29),(13,136,0))]:
 for o in demo.objects:
  if o.name.startswith(('FV_Roof','FV_BlueArch')) and abs(o.location.y-137)<.2:o.hide_render=name=='Cottage'
 cam=bpy.data.objects.new(name,bpy.data.cameras.new(name));studio.objects.link(cam)
 cam.location=pos;cam.data.lens=27;cam.rotation_euler=(V(aim)-V(pos)).to_track_quat('-Z','Y').to_euler()
 sc.camera=cam;sc.render.filepath=str(root/(name+'.png'))
 bpy.ops.render.render(write_still=True)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'ForgottenVillage.blend'),compress=True)
