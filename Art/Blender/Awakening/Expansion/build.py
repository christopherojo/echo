"""Echo / Awakening. Run in Blender 4.2 background mode. All dimensions in metres."""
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
palette=dict(pearl='efe2cd',ink='48384c',lilac='a480c5',mist='dac0ee',faint='b7a6d6',ghost='c697ff',water='93dafa',tile='735168',plaster='d6a77f',chalk='c3ada4',stone='a08c92',pale='ac9898',cool='908293',ash='908481',joint='716769',
 brass='dca956',bright='ffe097',bronze='905a33',oak='935e40',wood='744636',bark='4c3330',
 moss='84904b',leaf='b1b94e',pear='ead069',bud='c4677c',bloom='ed939e',petal='ffc7be',
 root='412d45',vein='d3a1ff',river='4e969c',foam='bde0d9')
mats={}
for name,h in palette.items():
 m=bpy.data.materials.new('AX_'+name)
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
kit=col('01   Props and Tangle')
demo=col('02   Additional scenery')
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
 me=bpy.data.meshes.new('AX_'+name)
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
begin();fruit((0,0,.104));end('Pear')
begin();tub(0,0,0,.35,.36)
for i in range(7):fruit((.226*cos(i*tau/7),.226*sin(i*tau/7),.364))
fruit((0,0,.45));end('Harvest')
begin();tub(0,0,0,.21,.46);ring((0,0,.48),.21,.019,'bronze',rx(pi/2));end('Bucket')
begin();tub(0,0,0,.365,.98);pole(0,0,.96,.026,.35,'oak');rim(0,0,.45,.405,.055,'bronze');end('Barrel')
begin()
for j in range(4):
 for i in [-1,1]:
  box((0,.37*i,.09+j*.18),(.85,.065,.17),'oak',.009)
  box((.42*i,0,.09+j*.18),(.065,.72,.17),'wood',.009)
 box(((j-1.5)*.202,0,.7),(.2,.73,.054),'oak',.009)
for s in [-1,1]:box((0,s*.413,.365),(1,.054,.104),'wood',.008,ry(.63))
end('Crate')
begin();wheel(0,0,0);finish('Wheel','hub X')
begin()
for i in range(6):box(((i-2.5)*.2,0,.59),(.19,1.78,.1),'oak')
for s in [-1,1]:
 wheel(s*.76,0,.52)
 box((s*.45,-.78,.47),(.11,3.2,.12),'wood')
 for y in [-.76,.76]:box((s*.58,y,.87),(.095,.09,.77),'wood')
 for j in range(3):box((s*.61,0,.741+j*.187),(.076,1.69,.157),'oak')
 box((s*.48,-1.8,.23),(.071,.08,.46),'wood')
rod((-.85,0,.51),(.85,0,.51),.087,'wood')
end('Handcart')
begin()
for s in [-1,1]:
 for y in [-.22,.22]:box((s*.77,y,.24),(.12,.1,.48),'wood')
 box((0,s*.143,.5),(2,.27,.099),'oak')
box((0,0,.25),(1.63,.098,.12),'wood');end('Bench')
begin()
for i in [-1,0,1]:
 box((i,0,.584),(.14,.16,1.168),'wood')
 pole(i,0,1.16,.162,.113,'oak',.01,4)
for z in [.41,.86]:box((0,-.104,z),(2.12,.085,.162),'oak')
end('Fence')
begin();lantern(0,0,0);end('Lantern')
begin()
box((0,0,1.19),(.156,.16,2.38),'wood')
box((.32,0,2.34),(.94,.153,.16),'oak')
rod((0,0,1.8),(.51,0,2.32),.078,'wood',n=5)
lantern(.63,0,1.64);end('LanternPost')
begin()
for i in range(3):
 t=i*tau/3;rod((.66*cos(t),.66*sin(t),0),(-.13*cos(t),-.13*sin(t),1.93),.053,'wood')
for i in range(6):ball((.49*cos(i*pi/3),.49*sin(i*pi/3),.105),(.22,.18,.122),'ash')
rod((0,0,1.69),(0,0,.77),.021,'bronze')
ball((0,0,.599),(.383,.383,.271),'ink',2);ring((0,0,.78),.307,.043,'bronze')
pole(0,0,.787,.017,.286,'oak');end('Cookfire')
begin()
for x in [-1.36,1.36]:
 for y in [-.66,.66]:box((x,y,1.16),(.12,.12,2.32),'wood')
for i in range(10):
 m='petal' if i%2 else 'tile'
 for s in [-1,1]:box(((i-4.5)*.318,s*.48,2.54),(.319,1.123,.068),m,.013,rx(-s*.5))
 box(((i-4.5)*.318,-.96,2.18),(.315,.065,.243),m)
box((0,-.375,.91),(3,.82,.121),'oak')
for j in range(9):box(((j-4)*.313,-.735,.445),(.306,.072,.89),'wood')
end('Stall')
begin()
for s in [-1,1]:box((1.69*s,0,1.12),(.12,.12,2.24),'wood')
limb([(-1.69,0,2.12),(0,0,1.88),(1.69,0,2.12)],[.021]*3,'oak')
for i in range(5):
 x=(i-2)*.56
 box((x,0,1.53+.14*abs(x)),(.48,.05,.736),['tile','plaster','chalk'][i%3],.018,rx(.12))
end('WashLine')
begin()
for j in range(3):
 for i in range(3-j):rod(((i-1+j*.5)*.212,-.41,.116+j*.18),((i-1+j*.5)*.212,.41,.116+j*.18),.105,'bark',n=7)
for y in [-.24,.24]:ring((0,y,.217),.311,.029,'oak',rx(pi/2))
end('Logs')
begin()
for i in range(3):
 x=.26*(i-1)
 pole(x,0,0,.26,.099,'moss',.106);pole(x,0,.26,.09,.106,'moss',.05)
 pole(x,0,.35,.116,.045,'moss');pole(x,0,.466,.04,.055,'oak')
end('Bottles')
begin()
for i in range(3):pole(0,0,.068*i,.123,.105,'chalk',.19)
end('Bowls')
begin()
ball((0,0,.175),(.135,.179,.175),'oak',2);ball((0,-.082,.367),(.121,.115,.118),'oak',2)
for s in [-1,1]:
 rod((s*.049,-.08,.445),(s*.108,.018,.704),.052,'oak',.018)
 ball((s*.058,-.181,.39),(.02,.02,.019),'ink')
 ball((s*.105,-.061,.07),(.075,.132,.07),'wood')
ball((0,.17,.19),(.074,)*3,'chalk');end('ToyHare')
begin()
box((0,0,.039),(.102,1.04,.072),'oak');box((0,-.28,.039),(.41,.094,.078),'wood')
for i in range(4):rod((0,-.5+.05*i,.04),(0,-.47+.05*i,.04),.058,'bark')
end('ToySword')
begin()
box((0,0,.74),(.176,.182,1.48),'wood')
for i in [0,1]:
 box((.26*(-1)**i,-.118,1.34-i*.344),(1.36,.105,.283),'oak',.024,ry(.074*(-1)**i))
 for j in [-1,1]:rod((.638*(-1)**i,-.18,1.29-i*.34),(.49*(-1)**i,-.18,1.29+j*.09-i*.34),.021,'chalk')
end('Waypost')
propnames=list(items)


def braid(count,span,amp):
 for i in range(count):
  pts=[]
  for j in range(17):
   t=j/16;a=t*2*pi+i*tau/count
   pts.append(((t-.5)*span,amp*sin(a),.16+amp*(1+cos(a))*.54))
  limb(pts,[.046 if i==1 else .105]*17,['root','vein','bark','bronze'][i])
 for j in [-1,1]:ring((j*span*.31,0,.16+.54*amp),amp+.062,.032,'brass',ry(pi/2))
begin();braid(4,4,.22);end('Conduit')
begin()
for i in range(8):
 a=i*tau/8
 limb([(r*cos(a+u),r*sin(a+u),z) for r,u,z in [(0,0,.4),(.5,.3,.15),(.95,.1,.26),(1.3,.32,.06),(1.72,0,.01)]],[.19,.134,.073,.041,.009],'root' if i%3 else 'bronze')
ball((0,0,.46),(.41,)*3,'vein',2)
for j in range(3):ring((0,0,.5),.512,.059,'brass',rz(j*pi/3)@rx(1.17))
end('RootHeart')
begin()
for i in range(6):
 t=i*tau/6
 rod((0,0,.121),(.37*cos(t),.37*sin(t),.039),.036,'bark',.008)
 rod((.06*cos(t),.06*sin(t),.34),(.288*cos(t),.288*sin(t),.621),.097,'pearl',.022)
pole(0,0,.05,.26,.058,'bronze')
ball((0,0,.44),(.142,)*3,'vein',2);end('NetworkFlower')
begin()
for i in range(9):
 x=rng.uniform(-.63,.63);y=rng.uniform(-.63,.63)
 rod((x,y,0),(x+.16,y,-rng.uniform(.75,2.14)),.344,stone(),.053,6)
for i in range(4):
 x=i*.39-.6
 limb([(x,-.8,0),(x-.18,-.85,-.56),(x+.14,-.73,-1.15),(x,-.61,-2.14)],[.128,.083,.05,.006],'root' if i!=2 else 'vein')
finish('Undercroft','top centre beneath a tile')
begin()
for i in range(4):
 box((0,0,.52+i*1.04),(1.32-i*.075,1.98,1.03),stone(),.041)
for i in range(17):
 a=i*pi/17;b=(i+1)*pi/17
 prism(*[[(3-r*cos(t),y,4.12+r*sin(t)) for r,t in [(2.5,a),(2.5,b),(3.5,b),(3.5,a)]] for y in [-.87,.87]],stone(),.028)
box((3,0,7.77),(6,2,.36),'pale')
for s in [-1,1]:box((3,s*.9,8.23),(6,.24,.65),'cool')
finish('Aqueduct','left pier, repeat 6 m')
begin()
for i in range(9):
 t=i*pi/16
 box((2.43-2.43*cos(t),0,2.43*sin(t)),(.49,.65,.414),'ghost',.024,ry(t))
finish('MemoryArch','spring point')
begin()
for x in [-1.5,1.5]:box((x,0,1.55),(.17,.2,3.1),'ghost')
box((0,0,3.08),(3.63,.26,.25),'ghost')
for s in [-1,1]:rod((s*1.79,0,3),(0,0,4.46),.149,'ghost',n=5)
for i in range(4):box((.38*i-.57,0,1.75),(.048,.11,1.26),'ghost')
for z in [1.11,2.38]:box((0,0,z),(1.54,.1,.087),'ghost')
end('MemoryFacade')
begin()
for j in range(3):
 for i in range(4):
  box((i-1.5,j*.12,.14+j*.34),(1,.83,.34),stone(),.022)
for x in [-1.75,1.75]:box((x,.12,1.23),(.42,.65,2.46),'ash')
end('RuinSteps')
begin()
for i in range(4):
 x=(i-1.5)*.93
 for j in range([4,2,1,3][i]):
  box((x,0,.31+j*.62),(.917,.66,.61),stone(),.029)
 box((x,0,[2.51,1.31,.68,1.98][i]),(.91,.72,.21),'pale',.034,ry(.16*sin(i)))
end('Breach')
begin()
for i in range(3):
 ps=[(sin(j*.41+i)*.22,cos(j*.41+i)*.172,j*.182) for j in range(20)]
 limb(ps,[.03+.018*cos(j*.71+i) for j in range(20)],'water')
for i in range(12):ball((rng.uniform(-.34,.34),rng.uniform(-.29,.29),rng.uniform(0,3.9)),(.057,.057,.11),'water')
end('RisingWater')
begin()
for k in range(2):
 limb([(i*.29-3.48,.37*sin(i*.26+k),.74*sin(i*.23+k*.22)) for i in range(25)],[.009+.018*sin(i*pi/24) for i in range(25)],'vein' if k else 'mist',5)
finish('MemoryThread','beam centre')
begin()
for i in range(13):
 x=rng.uniform(-.92,.92)
 box((x,rng.uniform(-.435,.435),rng.uniform(-.54,.54)),(.11,.088,rng.uniform(.18,.56)),rng.choice(['ash','vein','cool']),.018,ry(x))
finish('Splinters','cloud centre')
begin()
for i in range(7):
 x=i*.5-1.5
 box((x,0,.245),(.48,.59,.49),'cool',.02)
 if i in [0,4,6]:box((x,0,.78),(.48,.52,.57),'pale',.03)
for i in range(3):limb([(-1.83,.1*i,.4),(-1.42,-.34,.84),(-.82,-.43,.42),(-.02,-.38,.64),(.67,-.36,.35),(1.74,-.4,.68)],[.11,.097,.17,.09,.084,.026],['bark','vein','root'][i])
end('BoundWall')
tangles=list(items)[len(propnames):]
placements=[]
for n,o in items.items():
 o.data.transform(turn)
 export([o],root/'FBX'/(o.name+'.fbx'))
 o.data.transform(turn.inverted())
def place(n,x,y,z=0,a=0):
 o=items[n].copy();demo.objects.link(o);o.location=(x,y,z);o.rotation_euler.z=a
 placements.append(dict(module='AX_'+n,position=[x,z,y],yaw=-math.degrees(a)))
 return o
for row in [
 ('Pear',-3.84,-.74),('Pear',-4.07,-.85),('ToyHare',-4.3,.16,0,.67),('Harvest',-5.9,3.18),
 ('Fence',-6,5.56),('Bench',-6.56,4.45,0,-.55),('Lantern',-5.9,4.15,.55),
 ('Handcart',5.91,4.46,0,.54),('Harvest',5.81,4.56,.64),('Crate',6.92,3.31),('Barrel',6.9,4.26),
 ('Waypost',2.88,5.47),('LanternPost',-2.65,5.57),('Bucket',-4.86,9,-1),
 ('WashLine',-5.87,11.8,-1),('Stall',-6.34,8.23,-1,.2),('Bowls',-5.94,7.93,-.02),
 ('Bottles',7.43,7.56,-.05),('Cookfire',9.34,7.96,-1),('Logs',10.43,7.96,-1),('Wheel',10.85,8.55,-.46,.3),
 ('Conduit',-7.49,1.56,0,pi/2),('BoundWall',5.34,5.81),('Breach',10,11.7,-1),
 ('MemoryFacade',-6.43,12.45,-.77),('MemoryFacade',6.55,13.89,.67),
 ('RootHeart',-7.21,-2.22,-.03),('RisingWater',-8.32,-.92,.36),('RisingWater',9.22,1.08,-1.47),
 ('MemoryThread',-8.73,2.04,2.19,1.28),('MemoryThread',9.08,3.14,2.27,1.85),
 ('RuinSteps',-5,16,-1.6),('MemoryArch',2.28,10,3.35,pi)]:
 place(*row)
for x,y in [(-4.9,-1.62),(-5.1,-1.92),(6.88,1.82),(2.98,5.12),(-2.93,4.39)]:place('NetworkFlower',x,y)
for s in [-1,1]:
 for y in range(-5,6,2):place('Undercroft',s*7,y,-.4,-s*pi/2)
 for i in range(5):place('Splinters',s*(9+i*.89),i*3.5,1.86*sin(i))
for x in [-21,-15,-9,-3,3,9,15]:place('Aqueduct',x,29,-7.5)
bpy.context.view_layer.update()
for o in demo.objects:o.matrix_world=turn@o.matrix_world
bpy.context.view_layer.update()
export(demo.objects,root/'Scenery.fbx')
for o in demo.objects:o.matrix_world=turn.inverted()@o.matrix_world
(root/'modules.json').write_text(json.dumps(dict(modules=spec,palette=palette,unity=placements,props=propnames,tangle=tangles),indent=2))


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
roles=['Farmer','Carrier','Merchant','Elder','Child','Traveller','Woodcutter']
for ix,name in enumerate(roles):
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
  if ix==1 and s==1:
   tub(.34,-.117,.182,.16,.324)
   ring((.34,-.117,.526),.19,.013,'mist',rx(pi/2))
  if ix==3 and s==1:rod((.368,-.14,.019),(.24,-.126,.81),.027,'faint')
  if ix==2 and s==-1:ball((-.216,-.476,1.079),(.079,.079,.101),'pearl',2)
  bone('Fore'+tag,elbow,'Arm'+tag)
 def act(p,t):
  w=(1-cos(t))*.5
  p['Spine'].rotation_euler.x=.029*sin(t)+[.04,.065,.19,.32,.127,.107,.141][ix]
  p['Head'].rotation_euler.y=.25*sin(t)
  p['Head'].rotation_euler.x=[-.48*w,.12,.22,.034,.04,.02,.096][ix]
  if ix in [4,5,6]:
   for s,tag in [(-1,'L'),(1,'R')]:
    p['Thigh'+tag].rotation_euler.x=s*sin(t)*(.61 if ix==4 else .32)
    p['Shin'+tag].rotation_euler.x=(.61 if ix==4 else .32)*max(0,s*cos(t))
    p['Arm'+tag].rotation_euler.x=-s*sin(t)*(.08 if ix==6 else .34)
   p['Root'].location.y=.038*(1-cos(2*t))
  if ix==0:
   p['ArmL'].rotation_euler.x=-1.86*w
   p['ForeL'].rotation_euler.x=-.32*w
  if ix==1:p['ArmR'].rotation_euler.x=-.39*w
  if ix==2:
   p['Spine'].rotation_euler.y=.249*sin(t)
   p['ForeL'].rotation_euler.x=-.54*w
  if ix==3:p['Head'].rotation_euler.x+=.245*w
 bind(name,['Pick','Lift','Sort','Nod','Run','Walk','Haul'][ix],[120,120,90,120,24,40,60][ix],act,[1,.96,.98,.91,.66,1.03,1.06][ix])


start()
bone('Root',(0,0,0))
ball((0,0,.436),(.365,.386,.26),'root',2)
for y,r,m in [(-.345,.148,'bronze'),(-.392,.126,'brass'),(-.429,.099,'ink')]:
 rod((0,y,.476),(0,y-.058,.476),r,m,n=12)
ball((0,-.482,.476),(.071,.041,.071),'vein',2)
pole(0,0,.51,.24,.11,'brass',.033)
bone('Hull',(0,0,.38),'Root')
for s in [-1,1]:
 tag='L' if s<0 else 'R'
 for i in range(3):
  ball((s*(.174+.064*(i%2)),(i-1)*.186,.613),(.189,.195,.23),'pearl' if i!=1 else 'chalk',2)
 limb([(s*.04,.156,.72),(s*.138,.221,.879),(s*.254,.238,.988)],[.035,.105,.005],'pear')
 bone('Shell'+tag,(s*.283,0,.49),'Hull')
 for k in [-1,1]:
  a=(s*.222,k*.196,.391);b=(s*.46,k*.275,.287);c=(s*.517,k*.333,.012)
  rod(a,b,.071,'bark',.056);ball(b,(.083,)*3,'brass',2)
  bone('Hip'+tag+str(k),a,'Hull')
  rod(b,c,.052,'wood',.083)
  rod(V(b).lerp(V(c),.3),V(b).lerp(V(c),.47),.073,'brass')
  bone('Toe'+tag+str(k),b,'Hip'+tag+str(k))
def forage(p,t):
 p['Hull'].rotation_euler.x=.226*(1-cos(t))
 p['Hull'].location.y=-.045*(1-cos(t))
 for s,tag in [(-1,'L'),(1,'R')]:
  p['Shell'+tag].rotation_euler.z=-s*.135*(1-cos(2*t))
  for k in [-1,1]:
   p['Hip'+tag+str(k)].rotation_euler.x=-p['Hull'].rotation_euler.x
   p['Toe'+tag+str(k)].rotation_euler.x=.08*sin(t)*k
bind('Pipback','Forage',90,forage)
start();bone('Root',(0,0,0))
ball((0,0,.038),(.077,.128,.082),'bronze',2)
ball((0,-.114,.058),(.059,.053,.059),'vein',2)
for s in [-1,1]:rod((s*.034,-.143,.094),(s*.094,-.216,.197),.009,'brass',.003)
bone('Thorax',(0,0,0),'Root')
pole(0,0,-.299,.217,.124,'brass',.046)
ring((0,0,-.301),.127,.016,'bright')
ball((0,0,-.336),(.032,)*3,'vein')
bone('Chime',(0,0,-.062),'Thorax')
for s,tag in [(-1,'L'),(1,'R')]:
 for k in [0,1]:
  length=.666 if not k else .491
  a=(0,0,.06);b=(s*length,(-.24 if not k else .291),.148)
  c=V(a).lerp(V(b),.61)
  pts=[a,(c.x,c.y-.122,c.z),b,(c.x,c.y+.119,c.z)]
  prism(pts,[V(pt)+V((0,0,.015)) for pt in pts],'pearl' if not k else 'bright')
  for u,v in zip(pts,pts[1:]+pts[:1]):rod(u,v,.01,'brass',n=5)
  rod((0,0,.08),V(b)+V((0,0,.014)),.009,'oak',n=5)
  bone('Wing'+tag+str(k),a,'Thorax')
def hover(p,t):
 p['Thorax'].location.y=.08*sin(t)
 p['Chime'].rotation_euler.x=.217*cos(t)
 for s,tag in [(-1,'L'),(1,'R')]:
  for k in [0,1]:p['Wing'+tag+str(k)].rotation_euler.z=s*(.207+.59*sin(4*t-k*.45))
bind('Bellwing','Hover',30,hover)
sc.frame_end=361


# Sheets and assembled landscape
with bpy.data.libraries.load(str(root.parent/'Awakening.blend'),link=False) as (src,dst):
 dst.collections=['02   Awakening layout']
base=dst.collections[0];sc.collection.children.link(base)
base.hide_render=True;demo.hide_render=True;actors.hide_render=True
cam=bpy.data.objects.new('Lens',bpy.data.cameras.new('Lens'));studio.objects.link(cam);sc.camera=cam
sc.world=bpy.data.worlds.new('Violet');sc.world.use_nodes=True
bg=sc.world.node_tree.nodes.get('Background');bg.inputs[0].default_value=(.21,.151,.292,1)
sun=bpy.data.lights.new('Dawn','SUN');sun.energy=3.7;sun.angle=.16;sun.color=(1,.862,.746)
light=bpy.data.objects.new('Dawn',sun);studio.objects.link(light);light.rotation_euler=(.52,-.51,-.33)
sc.render.engine='CYCLES';sc.cycles.samples=4;sc.cycles.max_bounces=2;sc.cycles.use_denoising=True
sc.view_settings.view_transform='AgX';sc.view_settings.look='AgX - Medium High Contrast'
def render(name,w,h,pos,aim,ortho=0):
 cam.location=pos;cam.rotation_euler=(V(aim)-V(pos)).to_track_quat('-Z','Y').to_euler()
 cam.data.type='ORTHO' if ortho else 'PERSP'
 if ortho:cam.data.ortho_scale=ortho
 else:cam.data.lens=28
 sc.render.resolution_x=w;sc.render.resolution_y=h
 sc.render.filepath=str(root/(name+'.png'))
 if not test:bpy.ops.render.render(write_still=True)
def sheet(names,n,step,scales,aim):
 for key,o in items.items():
  o.hide_render=key not in names
  if o.hide_render:continue
  i=names.index(key)
  size=scales.get(key,1)
  o.scale=(size,)*3;o.rotation_euler.z=-.36
  o.location=((i%n-(n-1)*.5)*step,aim+(1.5-i//n)*step*1.06,0)
  if key=='Aqueduct':o.location.x-=1.05
  if key=='Undercroft':o.location.z=1.6
  if key=='MemoryArch':o.location.x-=.8
  if key=='Wheel':o.location.y+=.95
  if key=='LanternPost':o.location.x+=.22
  if key=='Handcart':o.location.y+=.83
  if key=='MemoryFacade':o.scale=(.74,)*3
  if key=='NetworkFlower':o.location.y+=.93
sheet(propnames,5,3.6,{'Pear':4,'Lantern':2,'ToyHare':2,'Stall':.74,'Wheel':1.65,'Bottles':2,'Bowls':3,'ToySword':1.65,'WashLine':.76},0)
render('Props',1440,1080,(0,-25,21),(0,0,.62),18.8)
sheet(tangles,4,5.4,{'Aqueduct':.358,'MemoryArch':.85,'MemoryThread':.7,'NetworkFlower':2,'RootHeart':1.12},0)
render('Tangle',1440,1080,(0,-25,22),(0,0,.75),22.6)
for i,o in enumerate(items.values()):
 o.hide_render=False;o.scale=(1,)*3;o.rotation_euler.z=0;o.location=(45+(i%6)*9,-(i//6)*9,0)
kit.hide_render=True;kit.hide_viewport=True
actors.hide_render=False
for i,(rig,body) in enumerate(units.values()):
 rig.location=((i%3-1)*2.87,(1-i//3)*4.25,.76 if i==8 else 0)
 rig.rotation_euler.z=-.47
sc.frame_set(38)
render('Cast',1250,1250,(0,-18,12),(0,0,.84),8.76)
for n,(rig,body) in units.items():body.hide_render=n not in ['Pipback','Bellwing']
units['Pipback'][0].location=(-.74,0,0);units['Bellwing'][0].location=(.72,0,.68)
sc.frame_set(3)
render('Creatures',1240,650,(0,-7,3),(0,0,.5),3.06)
places=[(-4.13,3.78,0,-.97),(-3.39,8.81,-1,.51),(6.55,8.41,-1,.2),(10.15,7.64,-1,-1.24),(-3.33,4.51,0,.39),(3.34,9.17,-1,.68),(6.1,2.05,0,-.41),(-4.05,-1.32,0,2.94),(-3.41,.65,2.04,.53)]
for (n,(rig,body)),(x,y,z,a) in zip(units.items(),places):
 rig.location=(x,y,z);rig.rotation_euler.z=a;rig.hide_render=True;rig.hide_set(True);body.hide_render=False
 actor_data[n].update(position=[x,z,y],headingFromSouth=math.degrees(a))
(root/'actors.json').write_text(json.dumps(actor_data,indent=2))
# A shaded violet interior with bright, translucent grazing edges.
for name in ['mist','faint','lilac','ghost','ink','pearl','oak','wood','bronze']:
 m=mats[name].copy();m.name='Memory_'+name
 nt=m.node_tree;ns=nt.nodes
 mix=ns.new('ShaderNodeMixShader');edge=ns.new('ShaderNodeLayerWeight');edge.inputs['Blend'].default_value=.29
 remap=ns.new('ShaderNodeMapRange');remap.inputs['To Min'].default_value=.22;remap.inputs['To Max'].default_value=.9
 nt.links.new(edge.outputs['Facing'],remap.inputs[0]);nt.links.new(remap.outputs[0],mix.inputs[0])
 bs=ns.get('Principled BSDF')
 bs.inputs['Base Color'].default_value=(.39,.17,.62,1)
 bs.inputs['Emission Color'].default_value=(.83,.32,1,1)
 bs.inputs['Emission Strength'].default_value={'mist':.85,'ink':.22,'lilac':.36,'pearl':1.4}.get(name,.57)
 nt.links.new(ns.new('ShaderNodeBsdfTransparent').outputs[0],mix.inputs[1]);nt.links.new(bs.outputs[0],mix.inputs[2])
 nt.links.new(mix.outputs[0],ns.get('Material Output').inputs[0])
 for n in roles:
  ob=units[n][1];ob.visible_shadow=False
  for sl in ob.material_slots:
   if sl.material==mats[name]:sl.link='OBJECT';sl.material=m
 for o in demo.objects:
  if o.name.startswith('AX_Memory'):
   for sl in o.material_slots:
    if sl.material==mats[name]:sl.link='OBJECT';sl.material=m
demo.hide_render=False;base.hide_render=False
bg.inputs[0].default_value=(.443,.213,.643,1)
sc.frame_set(31)
render('AwakeningPopulated',1800,1012,(0,-14,10),(0,3.9,0))
for a in bpy.context.screen.areas:
 if a.type=='VIEW_3D':
  sp=a.spaces.active;sp.region_3d.view_perspective='CAMERA';sp.overlay.show_overlays=False;sp.shading.color_type='MATERIAL'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'AwakeningExpanded.blend'))

