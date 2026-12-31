"""Echo / Duel Street and Fractured Bridge. Run in Blender 4.2 background mode. All dimensions in metres."""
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
palette=dict(dawn='ffd785',ice='9ce8ed',violet='d6a1ff',meadow='899059',goldcloth='d6923a',cliff='615678',pearl='efe2cd',ink='48384c',lilac='a480c5',mist='dac0ee',faint='b7a6d6',ghost='c697ff',water='93dafa',tile='735168',plaster='d6a77f',chalk='c3ada4',stone='a08c92',pale='ac9898',cool='908293',ash='908481',joint='716769',
 brass='dca956',bright='ffe097',bronze='905a33',oak='935e40',wood='744636',bark='4c3330',
 moss='84904b',leaf='b1b94e',pear='ead069',bud='c4677c',bloom='ed939e',petal='ffc7be',
 root='412d45',vein='d3a1ff',river='4e969c',foam='bde0d9')
mats={}
for name,h in palette.items():
 m=bpy.data.materials.new('FB_'+name)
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
demo=col('01   Duel Street')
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
 me=bpy.data.meshes.new('FB_'+name)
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


def deck(w,length,shift,material):
 for j in range(length):
  x0=-w/2
  for x1 in [k-w/2+.24*(j%2) for k in range(1,w)]+[w/2]:
   pts=[(x+y*shift,y) for x,y in [(x0,j),(x1,j),(x1,j+1),(x0,j+1)]]
   prism(*[[(x,y,z) for x,y in pts] for z in [-.32,0]],material or stone(),.023)
   x0=x1
begin()
deck(4,4,.5,None)
for s in [-1,1]:
 for j in range(4):
  box((s*1.91+.5*(j+.5),j+.5,.115),(.35,1.14,.23),'chalk',.026,rz(-.464))
finish('VillageRoad','south seam centre, +2 east and +4 north')
begin()
deck(4,4,-.5,None)
for i in range(6):
 x=-3.66+i*.655
 prism(*[[(x-.33,4,z),(x+.33,4,z),(x+.28,4.21,z),(x-.18,4.19+.27*(i%3),z)] for z in [-.44,0]],stone(),.02)
for s in [-1,1]:
 for j in range(4):box((s*1.87-.5*(j+.5),j+.5,.22),(.31,1.13,.44),stone(),.036,rz(.464))
finish('BrokenLanding','south seam centre, -2 west and +4 north')
begin()
for j in range(5):
 box(((j-2)*.414,0,.184),(.407,.69,.368),'cool',.046)
for j in range(3):
 box(((j-1)*.441,.04,.496),(.439,.52,.267),stone(),.046,ry(.027*j))
end('Hurdle')
begin()
for i in range(3):
 x=(i-1)*.7
 for s in [-1,1]:rod((x+s*.158,0,.02),(x,.325,.02),.034,'brass',n=5)
finish('ChainMarks','three fixed sockets beneath practice FX')
begin()
for s in [-1,1]:
 for j in range(4):
  box((s*.475,j*.708,.021),(.05,.49,.025),'mist',.006)
finish('PracticeLane','visual footprint, start of 1 x 2.8 m strip')
begin()
for j in range(3):box((0,0,.228+j*.434),(.65,.61,.43),stone(),.041)
pole(0,0,1.29,.093,.372,'brass',n=8)
for s in [-1,1]:
 rod((s*.249,0,1.38),(s*.161,0,1.956),.059,'bronze',.019)
ball((0,0,1.62),(.139,.139,.229),'vein',2)
end('MemoryPost')
begin()
for k in range(12):
 t=k*pi/6
 ball((.62*cos(t),.62*sin(t),-.14),(.69,.64,.25),'meadow')
box((0,0,-.324),(2,2,.6),'meadow',.015)
finish('GrassBank','scenery edge')
begin()
for i in range(9):
 x=rng.uniform(-.72,.72);y=rng.uniform(-.37,.37)
 h=rng.uniform(.095,.23)
 rod((x,y,0),(x,y,h),.012,'moss',n=4)
 for j in range(5):ball((x+.061*cos(j*tau/5),y+.061*sin(j*tau/5),h),(.06,.048,.043),'pearl')
 ball((x,y,h+.035),(.035,)*3,'pear')
end('Daisies')
begin()
for j in range(6):
 x=(j%3-1)*.79;y=(j//3-.5)*1.07
 rod((x+.28,y,-rng.uniform(3.6,8.3)),(x,y,-.17),.09,'cliff',.826,6)
finish('Cliff','underside of 2 m terrace')
begin()
pole(0,0,0,2.93,.088,'wood',.058)
pole(0,0,2.75,.29,.112,'brass')
rod((-.2,0,2.68),(1.61,0,2.68),.045,'oak')
for i in range(6):
 x=.154+i*.245
 box((x,.081*sin(i),2.41),(.261,.078,.54-.046*i),'goldcloth',.018,rz(.24*cos(i)))
end('OrchardPennant')
begin()
for i in range(9):
 for sign in [-1,1]:
  box(((i-4)*.486,.83*sign,2.71),(.475,1.955,.109),'goldcloth' if i%3 else 'pear',.019,rx(-sign*.48))
for x in [-1.97,1.97]:
 for y in [-1.38,1.38]:box((x,y,1.2),(.146,.14,2.4),'oak')
box((0,-1.64,2.15),(4.35,.103,.27),'goldcloth')
end('MarketCanopy')
begin()
box((0,0,1.49),(2,2,3),'cliff',.068)
for x in [-.51,.51]:
 for z in [.88,2.11]:box((x,-1.018,z),(.354,.056,.629),'bright')
for s in [-1,1]:box((s*.58,0,3.48),(1.67,2.52,.176),'root',.035,ry(s*.714))
pole(.5,.56,3.53,.995,.141,'cool')
end('ValleyHouse')
# Three mutually exclusive histories, aligned to one pivot. Width and course
# deliberately differ. No version has a real walkable collider.
routes={}
for name,mat in [('OldSpan','dawn'),('FloodSpan','ice'),('SpiralSpan','violet')]:
 begin()
 def point(t):
  if mat=='dawn':return V((-1.22*t-.02*t*t,t*.67,.24*sin(t*.34)))
  if mat=='ice':return V((-.49*t+.76*sin(t*.32),t,.45*sin(t*.42)))
  return V((1.62*sin(.42*t)+.036*t,t,.099*t))
 routes[name]=[list(point(j)) for j in range(27)]
 for j in range(26):
  p=point(j);q=point(j+1);n=(q-p).normalized();u=V((n.y,-n.x,0)).normalized()
  w=1.17 if mat=='dawn' else .81 if mat=='ice' else .57
  if mat!='violet':
   for i in [-1,1]:
    a=p+u*w*.5*i;b=q+u*w*.5*i
    if mat=='ice' and j%6==3:continue
    box((a+b)*.5,(w-.04,(q-p).length*.85,.124),mat,.025,rz(math.atan2(-n.x,n.y)))
  for s in [-1,1]:
   a=p+s*w*u;b=q+s*w*u
   rod(a,b,.026,mat,n=5)
   if j%4==3:rod(a,a+V((0,0,.76)),.059,mat,.029)
  if j%5==3:
   rod(p,p-V((0,0,2.17)),.251,mat,.042,6)
   if mat=='dawn':
    for k in range(14):
     def arc(v):return p+u*(w*cos(v*pi/14))+V((0,0,1.62*sin(v*pi/14)))
     rod(arc(k),arc(k+1),.062,mat)
  if mat=='violet':
   rod(p,q,.174,mat,n=7)
 finish(name,'common fractured lip, entire memory')
for n,o in items.items():
 o.data.transform(turn)
 export([o],root/'FBX'/(o.name+'.fbx'))
 o.data.transform(turn.inverted())
# Link the existing kits, preserving palette keys and local mesh pivots.
lib={'FB_'+n:o for n,o in items.items()}
for source,prefix,names in [
 ('Awakening/Awakening.blend','AW_','Flagstone1 Flagstone2 Flagstone3 ArchLeft ArchRight Grass WallBreak Wall Marker Petals Drift HouseRuin HouseMemory PearTree PearBloom PearSeal'),
 ('Awakening/Expansion/AwakeningExpanded.blend','AX_','Aqueduct Splinters LanternPost BoundWall Breach Waypost MemoryFacade NetworkFlower Conduit Stall RisingWater')]:
 with bpy.data.libraries.load(str(root.parent/source)) as (src,dst):
  wanted=[prefix+n for n in names.split()]
  assert set(wanted)<=set(src.objects)
  dst.objects=wanted[:]
 for name,o in zip(wanted,dst.objects):lib[name]=o
bridge=col('02   Fractured Bridge')
layer=demo
placements=[]
def put(key,x,y,z=0,a=0):
 o=bpy.data.objects.new(key,lib[key].data)
 layer.objects.link(o);o.location=(x,y,z);o.rotation_euler.z=a
 placements.append(dict(section=layer.name,module=key,position=[round(x,3),round(z,3),round(y,3)],yaw=round(-math.degrees(a),3)))
 return o
def floor(x,y):put('AW_Flagstone'+str(rng.randint(1,3)),x,y,0,rng.randrange(4)*pi/2)
def strip(start,stop,half):
 for y in range(start+1,stop,2):
  for x in range(1-half,half,2):floor(x,y)
  for s in [-1,1]:
   put('AW_WallBreak' if y%4==1 else 'AW_Wall',s*(half-.209),y,0,s*pi/2)
   put('AW_Grass',s*(half-.526),y,0,pi/2)
   if y%4==1:put('AW_Petals',s*(half-.96),y)
   put('FB_Cliff',s*(half-.91),y,-.28)
for a,b,w in [(20,32,3),(32,44,7),(44,50,3),(50,62,7),(62,68,3),(68,80,7),(80,84,3),(84,92,6)]:strip(a,b,w)
put('FB_Hurdle',0,28)
for idx,y in enumerate([39,57,75]):
 for s in [-1,1]:
  put('FB_MemoryPost',s*3.34,y)
  put('AW_HouseRuin',s*8.39,y-.8,-.6,s*pi/2)
  put('AW_HouseMemory',s*8.87,y+.42,-.28,s*pi/2)
  put('AX_BoundWall',s*5,y+4.72)
  put('AX_NetworkFlower',s*4.83,y+4.15)
  put('AX_Splinters',s*7.33,y-3.66,2.78)
  put('AX_LanternPost',s*2.68,y+4.49,0,pi if s>0 else 0)
  put('AX_RisingWater',s*8.64,y+4.2,-1.2)
 put('AW_PearSeal',0,y)
put('FB_ChainMarks',0,36.68)
for y in [23,46,64,81]:
 for s in [-1,1]:
  put('AX_MemoryFacade',s*4.65,y,.09,pi*s/2)
  put('AW_Drift',s*5.85,y+2.8,1.25)
put('AW_PearTree',-4.51,88);put('AW_PearBloom',-4.51,88)
put('AW_PearSeal',0,88)
put('AX_Breach',4.3,89)
layer=bridge
strip(92,100,6)
put('FB_BrokenLanding',-3,100)
for name in routes:put('FB_'+name,-5,104,.028)
for x in [-6.47,-3.56]:put('AW_Marker',x,103.74)
for i in range(5):
 x=3+2*i;y=100+4*i
 put('FB_VillageRoad',x,y)
 for s in [-1,1]:
  put('AW_Marker',x+s*1.86,y)
  for j in [1,3]:
   xx=x+j*.5+2.53*s
   put('FB_GrassBank',xx,y+j,-.091)
   put('FB_Cliff',xx,y+j,-.34)
   put('FB_Daisies',xx,y+j,.02)
  if s==1 and i in [2,3,4]:
   for j in [1,3]:
    for delta in [4,6]:floor(x+delta,y+j)
   put('FB_MarketCanopy',x+5,y+2,0,-.49)
  elif i%2==1:put('FB_OrchardPennant',x+s*2.36,y+1)
put('AX_Waypost',.44,99.19)
put('AW_PearTree',5.07,96.72);put('AW_PearBloom',5.07,96.72)
for i in range(15):
 put('FB_Daisies',rng.choice([-1,1])*rng.uniform(3.3,5.57),rng.uniform(92,99))
for x in range(-34,7,6):put('AX_Aqueduct',x,124,-8.88)
for i in range(23):
 x=rng.uniform(-30,1);y=rng.uniform(107,130)
 put('FB_ValleyHouse',x,y,rng.uniform(-9,-4.12),rng.uniform(-.47,.47))
 put('AW_Drift',x,y,rng.uniform(-4.6,1.8))
for x,y in [(-17,109),(-9,116),(-1,113),(-22,117)]:
 put('AX_RisingWater',x,y,-5)
 put('AW_ArchLeft',x,y,-5)

for group,name in [(demo,'DuelStreet'),(bridge,'FracturedBridge')]:
 bpy.context.view_layer.update()
 for o in group.objects:o.matrix_world=turn@o.matrix_world
 bpy.context.view_layer.update()
 export(group.objects,root/(name+'.fbx'))
 for o in group.objects:o.matrix_world=turn.inverted()@o.matrix_world
 bpy.context.view_layer.update()
(root/'modules.json').write_text(json.dumps(dict(modules=spec,palette=palette,unity=placements),indent=2))
kit.hide_render=kit.hide_viewport=True
for key,color,alpha in [('AW_HouseMemory',(.65,.45,1),.19),('AX_MemoryFacade',(.7,.5,1),.25),('FB_OldSpan',(1,.65,.14),.69),('FB_FloodSpan',(.1,.85,1),.69),('FB_SpiralSpan',(.68,.25,1),.69)]:
 m=bpy.data.materials.new(key+' preview');m.use_nodes=True
 n=m.node_tree.nodes;link=m.node_tree.links.new
 mix=n.new('ShaderNodeMixShader');mix.inputs[0].default_value=alpha
 e=n.new('ShaderNodeEmission');e.inputs[0].default_value=(*color,1);e.inputs[1].default_value=1.65
 link(n.new('ShaderNodeBsdfTransparent').outputs[0],mix.inputs[1]);link(e.outputs[0],mix.inputs[2]);link(mix.outputs[0],n['Material Output'].inputs[0])
 for o in list(bridge.objects)+list(demo.objects):
  if o.name.startswith(key):
   for slot in o.material_slots:slot.link='OBJECT';slot.material=m
sc.world=bpy.data.worlds.new('Mist');sc.world.color=(.52,.42,.72)
sun=bpy.data.objects.new('Sun',bpy.data.lights.new('Sun','SUN'));studio.objects.link(sun)
sun.rotation_euler=(.64,-.62,-.5);sun.data.energy=3.4;sun.data.angle=.15;sun.data.color=(1,.83,.64)
sc.render.engine='CYCLES';sc.cycles.samples=4;sc.cycles.max_bounces=2;sc.cycles.use_denoising=True
sc.render.resolution_x=1440;sc.render.resolution_y=810;sc.render.resolution_percentage=100
for name,pos,aim in [('Street',(0,23,8),(0,38,0)),('Bridge',(1,89,11),(-1,106,0))]:
 cam=bpy.data.objects.new(name,bpy.data.cameras.new(name));studio.objects.link(cam)
 cam.location=pos;cam.data.lens=27;cam.rotation_euler=(V(aim)-V(pos)).to_track_quat('-Z','Y').to_euler()
 sc.camera=cam;sc.render.filepath=str(root/(name+'.png'))
 bpy.ops.render.render(write_still=True)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'FracturedBridge.blend'),compress=True)
