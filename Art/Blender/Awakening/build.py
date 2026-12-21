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
palette=dict(ghost='c697ff',water='93dafa',tile='735168',plaster='d6a77f',chalk='c3ada4',stone='a08c92',pale='ac9898',cool='908293',ash='908481',joint='716769',
 brass='dca956',bright='ffe097',bronze='905a33',oak='935e40',wood='744636',bark='4c3330',
 moss='84904b',leaf='b1b94e',pear='ead069',bud='c4677c',bloom='ed939e',petal='ffc7be',
 root='412d45',vein='d3a1ff',river='4e969c',foam='bde0d9')
mats={}
for name,h in palette.items():
 m=bpy.data.materials.new('AW_'+name)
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
kit=col('01   Awakening modules')
demo=col('02   Awakening layout')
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
 me=bpy.data.meshes.new('AW_'+name)
 for s in slots:me.materials.append(mats[s])
 bm.to_mesh(me);bm.free();me.update()
 assert not me.validate(),name
 o=bpy.data.objects.new(me.name,me);kit.objects.link(o);items[name]=o
 me.calc_loop_triangles()
 spec[name]=dict(pivot=pivot,triangles=len(me.loop_triangles),bounds_m=[[round(fn(v.co[i] for v in me.vertices),4) for i in range(3)] for fn in (min,max)],materials=slots)
def stone():return rng.choice(['stone','pale','cool','stone','pale'])

# Irregular flagstones clipped to a shared 2 m tile.
def tile(seed):
 R=random.Random(seed)
 pts=[((x+R.uniform(.22,.78))*.667-1,(y+R.uniform(.22,.78))*.667-1) for x in range(3) for y in range(3)]
 box((0,0,-.29),(2,2,.29),'joint',.007)
 for p in pts:
  poly=[(-1,-1),(1,-1),(1,1),(-1,1)]
  for q in pts:
   if p==q:continue
   def dist(u):return sum((u[i]-(q[i]+p[i])/2)*(q[i]-p[i]) for i in range(2))
   out=[]
   for a,c in zip(poly,poly[1:]+poly[:1]):
    u,v=dist(a),dist(c)
    if u<=0:out.append(a)
    if (u<=0)!=(v<=0):out.append(tuple(x+(y-x)*u/(u-v) for x,y in zip(a,c)))
   poly=out
  prism(*[[(x*.986+p[0]*.014,y*.986+p[1]*.014,z) for x,y in poly] for z in [-.17,0]],stone(),.017)
for i in range(3):
 begin();tile(i+92);finish('Flagstone'+str(i+1),'top centre 2 x 2')
begin()
for j in range(3):
 for i in range(2+j%2):
  w=2/(2+j%2)
  box((-1+w*(i+.5),0,-.65-j*.49),(w,.65,.49),stone(),.046)
finish('Rim','top centre, courses below floor')
for broken in [True,False]:
 begin()
 for j in range(3):
  cuts=[-1,0,1] if j!=1 else [-1,-.55,.51,1]
  for i,(a,c) in enumerate(zip(cuts,cuts[1:])):
   if broken and i+j>1:continue
   box(((a+c)/2,0,.16+j*.32),(c-a,.46,.32),stone(),.034)
 finish('WallBreak' if broken else 'Wall','base centre')
begin()
for j in range(8):
 box((0,0,.225+.45*j),(.69,.72,.45),stone(),.032)
for z in [.25,3.4]:box((0,0,z),(.91,.93,.21),'chalk',.035)
for i in range(7):
 def arch(a,r,y):return (2.35-r*cos(a),y,3.6+r*sin(a))
 a=i*.184;c=a+.182
 prism(*[[arch(t,r,y) for t,r in [(a,2),(c,2),(c,2.7),(a,2.7)]] for y in [-.36,.36]],stone(),.027)
finish('ArchLeft','base of pier, arch extends right')
begin()
for j in range(7):box((0,0,.22+.44*j),(.69,.74,.44),stone(),.035)
box((0,0,3.19),(.85,.84,.29),'chalk',.03)
box((-.07,0,3.52),(.5,.7,.42),'ash',.035,Matrix.Rotation(.19,3,'Y'))
finish('ArchRight','base of shattered pier')
begin()
for i in range(72):
 for radius,w in [(2.06,.041),(.89,.02)]:
  a=i*tau/72;c=a+tau/72
  if i%12==0:continue
  prism(*[[(r*cos(t),r*sin(t),z) for t,r in [(a,radius),(c,radius),(c,radius+w),(a,radius+w)]] for z in [.004,.012]],'brass')
for j in range(6):
 pts=[]
 for i in range(13):
  a=i*tau/12
  p=Matrix.Rotation(j*pi/3,3,'Z')@V((.44+.38*cos(a),.18*sin(a),.015))
  if pts:rod(pts[-1],p,.014,'bright',n=5)
  pts.append(p)
rod((0,0,.006),(0,0,.024),.12,'brass',n=12)
finish('PearSeal','overlay at plaza origin')
# Joined tapered polygon rings for trunk, roots and crown.
def limb(path,r,m='bark',n=7):
 path=list(map(V,path));rings=[]
 for i,p in enumerate(path):
  d=(path[min(i+1,len(path)-1)]-path[max(i-1,0)]).normalized()
  u=d.orthogonal().normalized() if not i else (u-d*d.dot(u)).normalized()
  v=d.cross(u)
  rings.extend(p+r[i]*(u*cos(j*tau/n)+v*sin(j*tau/n)) for j in range(n))
 k=len(rings)
 part(rings,[tuple(range(n)),tuple(range(k-n,k))]+[(i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j) for i in range(len(path)-1) for j in range(n)],m)
begin()
limb([(0,0,-.19),(.16,0,.57),(-.27,.06,1.18),(-.41,.15,1.85),(.12,.19,2.47),(.86,.11,2.91),(1.17,.2,3.68),(.99,.3,4.37),(1.4,.3,4.94)],[.89,.73,.61,.5,.42,.32,.22,.13,.025],n=11)
for i in range(11):
 a=i*tau/11
 limb([(r*cos(a+t),r*sin(a+t),z) for r,t,z in [(.28,-.6,1.17),(.67,-.23,.56),(1.24,.12,.23),(1.77,.23,.07),(rng.uniform(2,2.75),.1,-.06)]],[.23,.29,.17,.092,.015],'wood' if i%4==1 else 'bark')
tips=[]
for side in [-1,1]:
 for j in range(5):
  p=V((-.28,.1,1.58+j*.19)) if side<0 else V((.78,.12,2.8+j*.11))
  q=V((side*(2.82-.34*j),1.18*sin(j*2.4),2.4+j*.63))
  if side>0:q.x+=.65
  mid=p.lerp(q,.54)+V((0,.17,.25+.24*sin(j*3)))
  limb([p,p.lerp(mid,.41)+V((.03,.09,-.13)),mid,mid.lerp(q,.48)-V((0,.1,.16)),q],[.194,.164,.123,.083,.028])
  for k in range(5):
   b=mid.lerp(q,k/5)
   e=b+V((side*rng.uniform(.22,.7),rng.uniform(-.55,.55),rng.uniform(.25,.97)))
   limb([b,b.lerp(e,.48)+V((.09,.12,0)),e],[.07,.043,.012],n=5)
   tips.append((e,side))
   if k%2==1:
    h=b-V((0,0,.37))
    rod(b,h,.013,'oak',n=5)
    ball(h,(.09,.09,.16),'pear' if side<0 else 'oak')
    ball(h-V((0,0,.12)),(.146,.146,.17),'pear' if side<0 else 'wood',2)
finish('PearTree','foot of trunk')
begin()
for e,side in tips:
 for i in range(5 if side<0 else 1):
  p=e+V([rng.uniform(-.26,.26) for _ in range(3)])
  ball(p,(.19,.118,.1),'moss' if side<0 else 'oak')
  if side>0:continue
  for k in range(5):
   t=k*tau/5
   ball(p+V((.102*cos(t),-.091+.069*sin(t),.08+.079*sin(t))),(.084,.065,.08),'petal' if i%3 else 'bloom')
  ball(p+V((0,-.12,.1)),(.052,.05,.05),'bright')
finish('PearBloom','align to PearTree origin')
begin()
for i in range(29):
 x,y=rng.uniform(-.88,.88),rng.uniform(-.44,.44)
 ball((x,y,.019),(.058,.043,.017),rng.choice(['petal','bloom','bright']))
finish('Petals','ground')
begin()
for i in range(15):
 x,y=rng.uniform(-.5,.5),rng.uniform(-.16,.16)
 rod((x,y,0),(x+rng.uniform(-.13,.13),y+.06,rng.uniform(.1,.32)),.048,rng.choice(['leaf','moss']),.002,4)
finish('Grass','ground')
begin()
box((0,0,.39),(.44,.29,.78),'pale',.065)
rod((0,-.16,.72),(0,.16,.72),.224,'chalk',n=10)
rod((0,-.17,.72),(0,-.16,.72),.127,'bronze',n=8)
rod((0,-.18,.72),(0,-.17,.72),.086,'brass',n=6)
finish('Marker','ground')
begin()
for j in range(3):
 for i in range(12):
  t=tau*(i+j*.5)/12
  box((.85*cos(t),.85*sin(t),.16+j*.32),(.36,.43,.32),stone(),.025,Matrix.Rotation(t,3,'Z'))
for x in [-1,1]:box((x,0,1.45),(.18,.22,2.9),'wood')
box((0,0,2.85),(2.53,.27,.24),'oak')
rod((0,0,2.79),(0,0,1.18),.023,'brass')
rod((0,0,1.12),(0,0,1.54),.18,'oak',.23)
finish('Well','ground')
for intact in [False,True]:
 begin()
 for y in [-1.85,1.85]:
  for x in [-2.45,0,2.45]:
   box((x,y,1.62),(.21,.23,3.24),'wood')
   if x!=0:rod((x,y,2.34),(.68*x,y,3.13),.108,'oak',n=5)
  box((0,y,3.12),(5.56,.26,.24),'wood')
  if intact:
   box((0,y+.13,1.51),(4.92,.1,3),'plaster')
   box((-.97,y-.12,1.09),(1.19,.14,2.18),'wood')
   box((1.22,y-.11,1.77),(1.33,.11,1.35),'bright')
   for i in range(5):box((.56+.33*i,y-.2,1.77),(.059,.08,1.43),'wood',.005)
   for z in [1.09,1.75,2.45]:box((1.22,y-.2,z),(1.42,.08,.07),'wood',.005)
 for x in [-2.45,2.45]:
  if intact:box((x,0,1.5),(.16,3.7,3),'plaster')
  box((x,0,3.12),(.26,4.15,.23),'oak')
 box((0,0,4.73),(5.84,.27,.24),'wood')
 for i in range(7):
  x=-2.7+.9*i
  for sign in [-1,1]:
   if not intact and sign<0 and i in [1,3,4]:continue
   rod((x,0,4.76),(x,sign*2.49,2.96),.122,'oak',n=5)
 for side in [-1,1]:
  for j in range(6):
   for i in range(10):
    if not intact and (i in [3,4,5] or rng.random()<.16):continue
    f=(j+.5)/6
    box(((i-4.5)*.58,side*f*2.59,4.94-f*1.87),(.573,.58,.12),'tile' if (i+j)%5 else 'root',.015,Matrix.Rotation(-side*.63,3,'X'))
 finish('HouseMemory' if intact else 'HouseRuin','same centre, front faces south')
begin()
box((0,0,.88),(2.1,.97,.14),'oak')
for x in [-.9,.9]:
 for y in [-.35,.35]:box((x,y,.43),(.11,.11,.86),'wood')
for x in [-.64,.05,.68]:rod((x,0,.96),(x,0,1.1),.09,'pale',.19)
finish('Table','ground')
begin()
for i in range(5):
 box((rng.uniform(-.55,.55),rng.uniform(-.38,.38),rng.uniform(-.38,.38)),(.39,.32,.47),stone(),.04,Matrix.Rotation(i*.42,3,'X'))
finish('Drift','floating centre')
begin()
ball((0,0,-.06),(.147,.147,.195),'water',2)
rod((0,0,0),(0,0,.38),.137,'water',.002)
finish('Drop','floating centre')
# Source coordinates use +Y north. Rotate exported data for Unity's handedness.
def export(objects,file):
 bpy.ops.object.select_all(action='DESELECT')
 for o in objects:o.select_set(True)
 bpy.ops.export_scene.fbx(filepath=str(file),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,bake_anim=False,use_triangles=True)
turn=Matrix.Rotation(pi,4,'Z')
for n,o in items.items():
 o.data.transform(turn)
 export([o],root/'FBX'/(o.name+'.fbx'))
 o.data.transform(turn.inverted())
placements=[]
def put(n,x,y,z=0,a=0):
 o=items[n].copy();demo.objects.link(o)
 o.location=(x,y,z);o.rotation_euler.z=a
 placements.append(dict(module='AW_'+n,position=[x,z,y],yaw=round(-math.degrees(a),4)))
 return o
for y in range(-5,20,2):
 w=8 if y<=5 else 2
 for x in range(-w+1,w,2):
  put('Flagstone'+str(rng.randint(1,3)),x,y,0,rng.randrange(4)*pi/2)
  if y==-5:put('Rim',x,-5.68)
  if y==5 and abs(x)>2:put('Rim',x,5.68)
 for sign in [-1,1]:
  put('Rim',sign*(w-.32),y,0,pi/2)
  if y not in [9,11] and (y>=5 or sign==1):
   put('WallBreak' if y%4==1 else 'Wall',sign*(w-.23),y,0,sign*pi/2)
  if y%4==1:put('Marker',sign*(w-.47),y-.83)
  put('Grass',sign*(w-.7),y+.25,0,pi/2)
for n in ['PearTree','PearBloom']:put(n,-5.48,.8)
put('PearSeal',0,0)
for i in range(10):put('Petals',rng.uniform(-6.2,-2.9),rng.uniform(-3,2.5),0,i)
for i in range(12):put('Grass',rng.uniform(-7,7),rng.choice([-5.6,5.6]),0,i)
put('ArchLeft',-2.32,10);put('ArchRight',2.32,10)
# Scenery on detached islands, outside the playable surface
for side in [-1,1]:
 for x in [3,5,7,9,11]:
  for y in [8,10,12]:
   if side<0 and x>7:continue
   put('Flagstone1',side*x,y,-1)
   if y==8:put('Rim',side*x,7.32,-1)
put('Well',-3.86,10,-1)
put('HouseRuin',7,10,-1,-.24)
put('HouseMemory',8.25,11.6,-.76,-.24)
put('Table',6.8,7.6,-1,-.24)
for i in range(32):
 sign=rng.choice([-1,1]);y=rng.uniform(-4,19);x=sign*rng.uniform(8.9,14)
 put('Drift',x,y,rng.uniform(-3,3),i)
for i in range(13):put('Drop',rng.choice([-1,1])*rng.uniform(7.5,9.3),rng.uniform(-3,6),rng.uniform(.4,4))
for x,y,z in [(-11,16,0),(-8,15,-1),(10,18,-1),(-4,21,0)]:put('ArchLeft',x,y,z)
(root/'modules.json').write_text(json.dumps(dict(modules=spec,palette=palette,unity=placements),indent=2))
# A single drag-in layout alongside the individual meshes.
bpy.context.view_layer.update()
for o in demo.objects:o.matrix_world=turn@o.matrix_world
bpy.context.view_layer.update()
export(demo.objects,root/'AwakeningLayout.fbx')
for o in demo.objects:o.matrix_world=turn.inverted()@o.matrix_world
# Translucent preview of the remembered house, separate material in Unity.
mem=next(o for o in demo.objects if o.name.startswith('AW_HouseMemory'))
m=mats['ghost'];nt=m.node_tree
mix=nt.nodes.new('ShaderNodeMixShader');mix.inputs[0].default_value=.21
glow=nt.nodes.new('ShaderNodeEmission');glow.inputs[0].default_value=(.94,.33,1,1);glow.inputs[1].default_value=2
nt.links.new(nt.nodes.new('ShaderNodeBsdfTransparent').outputs[0],mix.inputs[1])
nt.links.new(glow.outputs[0],mix.inputs[2])
nt.links.new(mix.outputs[0],nt.nodes.get('Material Output').inputs[0])
for slot in mem.material_slots:slot.link='OBJECT';slot.material=m
mem.visible_shadow=False
for i,o in enumerate(items.values()):o.location=(38+(i%5)*8,-(i//5)*8,0)
cam=bpy.data.objects.new('Awakening lens',bpy.data.cameras.new('Lens'));studio.objects.link(cam);sc.camera=cam
sc.world=bpy.data.worlds.new('Tangle');sc.world.use_nodes=True
bg=sc.world.node_tree.nodes.get('Background');bg.inputs[0].default_value=(.49,.23,.72,1);bg.inputs[1].default_value=.91
sun=bpy.data.lights.new('Dawn','SUN');sun.energy=4.1;sun.angle=.15;sun.color=(1,.81,.62)
light=bpy.data.objects.new('Dawn',sun);studio.objects.link(light);light.rotation_euler=(.52,-.51,-.33)
sc.render.engine='CYCLES';sc.cycles.samples=6;sc.cycles.max_bounces=2;sc.cycles.use_denoising=True
sc.render.resolution_percentage=50 if test else 100
sc.view_settings.view_transform='AgX';sc.view_settings.look='AgX - Medium High Contrast'
def lens(loc,aim):
 cam.location=loc;cam.rotation_euler=(V(aim)-V(loc)).to_track_quat('-Z','Y').to_euler()
def render(name,w,h):
 sc.render.resolution_x=w;sc.render.resolution_y=h
 sc.render.filepath=str(root/(name+'.png'))
 bpy.ops.render.render(write_still=True)
demo.hide_render=True
cam.data.type='ORTHO';cam.data.ortho_scale=40
lens((58,-52,36),(54,-16,1));render('Kit',1500,1350)
demo.hide_render=False;kit.hide_render=True;kit.hide_viewport=True
cam.data.type='PERSP';cam.data.lens=28
lens((0,-14,10),(0,3.9,0));render('Awakening',1800,1012)
for area in bpy.context.screen.areas:
 if area.type=='VIEW_3D':
  sp=area.spaces.active;sp.region_3d.view_perspective='CAMERA';sp.overlay.show_overlays=False;sp.shading.color_type='MATERIAL';sp.shading.show_cavity=True
bpy.context.preferences.filepaths.save_version=0
if not test:bpy.ops.wm.save_as_mainfile(filepath=str(root/'Awakening.blend'))

