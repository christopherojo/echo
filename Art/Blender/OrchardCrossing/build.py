"""Echo / Orchard Crossing. Run in Blender 4.2 background mode. All dimensions in metres."""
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
palette=dict(chalk='d1bb9f',stone='b7a891',pale='c7b79f',cool='a3988e',ash='908481',joint='716769',
 brass='dca956',bright='ffe097',bronze='905a33',oak='935e40',wood='744636',bark='4c3330',
 moss='84904b',leaf='b1b94e',pear='ead069',bud='c4677c',bloom='ed939e',petal='ffc7be',
 root='412d45',vein='d3a1ff',river='4e969c',foam='bde0d9')
mats={}
for name,h in palette.items():
 m=bpy.data.materials.new('OC_'+name)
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
kit=col('01   Orchard modules')
demo=col('02   Crossing layout')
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
 me=bpy.data.meshes.new('OC_'+name)
 for s in slots:me.materials.append(mats[s])
 bm.to_mesh(me);bm.free();me.update()
 assert not me.validate(),name
 o=bpy.data.objects.new(me.name,me);kit.objects.link(o);items[name]=o
 me.calc_loop_triangles()
 spec[name]=dict(pivot=pivot,triangles=len(me.loop_triangles),bounds_m=[[round(fn(v.co[i] for v in me.vertices),4) for i in range(3)] for fn in (min,max)],materials=slots)
def stone():return rng.choice(['stone','pale','cool','stone','pale'])
def paving(w,d,n,k,depth=.32):
 box((0,0,-depth/2-.055),(w,d,depth-.11),'joint',.012)
 for i in range(n):
  for j in range(k):
   box(((i+.5)*w/n-w/2,(j+.5)*d/k-d/2,-.074),(w/n-.008,d/k-.008,.148),stone(),rng.uniform(.021,.036))
for name,w,d,n,k in [('Paving_A',2,2,2,2),('Paving_B',2,2,3,2),('Landing',4,4,4,4),('BridgeDeck',4,2,4,2)]:
 begin();paving(w,d,n,k);finish(name,'walkable top centre')
for broken in [False,True]:
 begin()
 for j in range(3):
  cuts=[-1,0,1] if j!=1 else [-1,-.5,.5,1]
  if broken:cuts=[[-1,0,1],[-1,-.5,.38],[-1,-.23]][j]
  for a,c in zip(cuts,cuts[1:]):
   box(((a+c)/2,0,.155+j*.31),(c-a,.49 if j==2 else .44,.31),'chalk' if j==2 else stone(),.035)
 if broken:
  for x in [.55,.82]:ball((x,0,.36),(.14,.12,.09),'ash')
 finish('Parapet_Broken' if broken else 'Parapet','base centre, length on X')
begin()
for z,w,h,m in [(.12,.8,.24,'ash'),(.285,.72,.09,'chalk'),(.72,.56,.8,'stone'),(1.11,.65,.11,'brass'),(1.26,.73,.19,'chalk'),(1.41,.57,.14,'pale')]:
 box((0,0,z),(w,w,h),m,.028)
finish('Pier','base centre')
begin()
for i in range(5):
 h=(i+1)*.2
 box((0,i*.5+.25,h/2),(3,.5,h),stone(),.022)
 for x in [-1.22,1.22]:box((x,i*.5+.25,h+.005),(.12,.46,.014),'brass',.004)
 for s in [-1,1]:box((s*1.75,i*.5+.25,(h+.3)/2),(.5,.5,h+.3),'pale',.034)
finish('Steps','lower edge centre, ascend +Y, run 2.5, rise 1')
begin()
for j in range(6):
 for i in range(4):box(((i-1.5),j-2.5,-.14),(.998,.995,.28),stone(),.027)
for s in [-1,1]:
 box((0,s*2.7,-1.78),(3.96,.6,3.04),'cool',.045)
 for side in [-1,1]:
  box((side*1.87,s*2.6,-.136),(.19,.22,.283),'brass',.015)
for i in range(15):
 def pt(j,outer):
  a=pi*j/15
  return (2.4*cos(a),-.27 if outer else -2.52+1.78*sin(a))
 prism(*[[(x,*pt(j,h)) for j,h in [(i,0),(i+1,0),(i+1,1),(i,1)]] for x in [-1.96,1.96]],stone(),.017)
 for side in [-1,1]:
  def arch(j,r):return (2.4*cos(pi*j/15),-2.52+r*sin(pi*j/15))
  prism(*[[(x*side,*arch(j,r)) for j,r in [(i,1.78),(i+1,1.78),(i+1,2.16),(i,2.16)]] for x in [1.95,1.995]],'brass' if i==7 else 'chalk',.012)
finish('BridgeArch','deck centre, 4 wide, 6 along Y')

# Wheel turns around local X. Rim planks are annular wedges.
begin()
for i in range(20):
 a=tau*i/20;c=tau*(i+1)/20
 for side in (-1,1):
  prism(*[[(side*x,r*cos(h),r*sin(h)) for h,r in [(a,1.75),(c,1.75),(c,2.09),(a,2.09)]] for x in [.44,.63]],'oak' if i%3 else 'wood',.016)
  rod((side*.62,1.91*cos(a),1.91*sin(a)),(side*.66,1.91*cos(a),1.91*sin(a)),.052,'brass')
 box((0,2*cos(a),2*sin(a)),(1.04,.48,.095),'wood',.014,Matrix.Rotation(a,3,'X'))
 if i%2==0:
  box((0,1.02*cos(a),1.02*sin(a)),(.88,1.77,.18),'oak',.022,Matrix.Rotation(a,3,'X'))
rod((-.77,0,0),(.77,0,0),.44,'wood',n=16,b=.03)
rod((-1,0,0),(1,0,0),.22,'brass',n=16,b=.02)
for s in [-1,1]:rod((s*.66,0,0),(s*.82,0,0),.49,'brass',n=16,b=.025)
finish('MillWheel','axle centre, spin around X')
begin()
for s in [-1,1]:
 for i in range(5):box((s*1.23,0,i*.4+.2),(.54,.84,.4),stone(),.036)
 box((s*1.23,0,2.08),(.63,.96,.16),'chalk')
for i in range(7):box((.275*(i-3),0,1.08),(.27,.18,1.44),'oak' if i%3 else 'wood',.012)
for z in [.59,1.57]:box((0,-.13,z),(2,.12,.13),'bronze',.015)
box((0,0,1.94),(2.07,.37,.23),'wood')
rod((0,0,1.58),(0,0,2.56),.067,'brass')
for i in range(12):
 a=tau*i/12;c=a+tau/12
 rod((.39*cos(a),.39*sin(a),2.55),(.39*cos(c),.39*sin(c),2.55),.047,'brass')
 if i%3==0:rod((0,0,2.55),(.39*cos(a),.39*sin(a),2.55),.033,'brass')
finish('Sluice','base centre, outlet toward -Y')
begin()
box((0,0,-.065),(2,2,.13),'river',.005)
for i in range(16):
 x=rng.uniform(-.85,.85);y=rng.uniform(-.7,.7)
 ball((x,y,.001),(.024,rng.uniform(.06,.28),.006),'foam' if i%4==0 else 'river')
finish('Millstream','water surface centre')
def branch(path,r,m='bark'):
 for a,c,w,t in zip(path,path[1:],r,r[1:]):rod(a,c,w,m,t)
 for p,w in zip(path[1:-1],r[1:-1]):ball(p,(w*1.06,)*3,m)
begin()
branch([(0,0,-.15),(-.2,0,1.2),(.22,.11,2.3),(.08,0,3.45)],[.51,.34,.25,.13])
for i in range(7):
 a=i*2.4;u=V((cos(a),sin(a),0))
 branch([(0,0,.55),u*.55+V((0,0,.12)),u*1.06],[.24,.15,.015])
 h=2.9+.26*(i%4);tip=u*(1.62+.24*sin(i))+V((0,0,h))
 branch([(-.1,0,1.55+i*.16),u*.78+V((0,0,h-.62)),tip],[.21,.14,.07])
 for j in range(6):
  p=tip+V((rng.uniform(-.66,.66),rng.uniform(-.66,.66),rng.uniform(-.2,.53)))
  ball(p,(.75,.68,.54),['bud','bloom','bloom','petal','bloom','petal'][j])
 for j in range(19):
  p=tip+u*rng.uniform(.65,1.05)+V((rng.uniform(-.45,.45),rng.uniform(-.45,.45),rng.uniform(-.28,.65)))
  ball(p,(.19,.18,.13),rng.choice(['petal','bloom']))
 rod(tip,tip-V((0,0,.65)),.025,'wood')
 ball(tip-V((0,0,.68)),(.126,.126,.18),'pear',2)
for j in range(12):ball((rng.uniform(-.8,.8),rng.uniform(-.8,.8),4.25+rng.random()*.52),(.93,.89,.66),rng.choice(['bloom','petal']))
finish('PearTree','trunk base')
begin()
for i in range(19):
 x=rng.uniform(-.36,.36);y=rng.uniform(-.22,.22)
 a=rng.random()*tau
 rod((x,y,-.025),(x+.19*cos(a),y+.19*sin(a),rng.uniform(.1,.39)),.065,'leaf' if i%3 else 'moss',.004,3)
finish('Grass','base centre')
begin()
for i in range(24):
 x=rng.uniform(-.8,.8);y=rng.uniform(-.5,.5)
 ball((x,y,.016),(.084,.052,.015),rng.choice(['petal','bloom']))
finish('PetalDrift','ground centre')
begin()
for j in range(3):
 path=[(x*.5,.22*sin(x*1.1+j*2),.24+.18*cos(x*1.1+j*2)+.28*sin(x*.39)) for x in range(9)]
 branch(path,[.22-.018*i for i in range(9)],'root')
 if j==0:
  branch([(x,y,z+.18-.013*i) for i,(x,y,z) in enumerate(path)],[.043]*9,'brass')
  for i in [2,5]:
   p=V(path[i]);ball(p+V((0,0,.21)),(.15,.15,.08),'bronze');ball(p+V((0,0,.27)),(.09,.09,.08),'vein')
finish('NetworkBraid','starts at X=0, grows to X=4')
begin()
box((0,0,0),(.86,.88,.48),'pale',.048)
box((0,0,-.51),(.79,.8,.41),'cool',.05)
box((0,0,-.27),(.78,.79,.085),'vein',.012)
finish('EchoBlock','centre of upper stone')
begin()
for i in range(24):
 if i%6==0:continue
 a=i*pi/48;c=(i+1)*pi/48
 prism(*[[(r*cos(t),r*sin(t),z) for r,t in [(3.96,a),(4.04,a),(4.04,c),(3.96,c)]] for z in [.002,.014]],'brass',.003)
for i in range(0,24,6):
 a=(i+.5)*pi/48;rod((4*cos(a),4*sin(a),0),(4*cos(a),4*sin(a),.025),.116,'brass')
finish('InlayQuarter','centre of 4 m radius circle, repeat at 90 degrees')


begin()
for i in range(14):
 a=tau*i/14
 box((.41*cos(a),.41*sin(a),.24),(.07,.176,.48),'oak' if i%2 else 'wood',.012,Matrix.Rotation(a,3,'Z'))
for z in [.09,.38]:rod((0,0,z),(0,0,z+.05),.453,'bronze',n=14)
for i in range(12):
 a=tau*i/12;d=.275 if i<8 else .128
 p=V((d*cos(a),d*sin(a),.49+.08*(i>=8)))
 ball(p,(.117,.115,.143),'pear');rod(p,p+V((.035,0,.19)),.013,'bark')
finish('HarvestBasket','base centre')
begin()
for i in range(6):
 a=i*2.4;p=V((.16*i*cos(a),.13*i*sin(a),.114))
 ball(p,(.122,.122,.124),'pear',2);rod(p,p+V((.16,.02,.1)),.023,'bark')
finish('FallenPears','ground centre')
begin()
for s in [-1,1]:
 for i in range(5):
  box((s*2.32,0,i*.52+.26),(.63,.78,.52),stone(),.034)
 for z in [.14,2.49]:box((s*2.32,0,z),(.83,.9,.17),'brass',.018)
 for i in range(7 if s<0 else 4):
  a=i*pi/16;c=a+pi/16
  prism(*[[(s*r*cos(t),y,2.6+r*sin(t)) for r,t in [(2,a),(2.64,a),(2.64,c),(2,c)]] for y in [-.38,.38]],stone(),.028)
finish('SplitArch','opening centre, 4 m clear')
begin()
for i in range(5):
 a=i*tau/5
 box((.32*cos(a),.32*sin(a),.09),(.48,.23,.18),'ash',.02,Matrix.Rotation(a,3,'Z'))
for i in range(3):
 x,y,z=[(-.21,0,.42),(.03,.05,.85),(.23,0,.53)][i]
 rod((x,y,.14),(x*1.5,y,z),.13,'vein',.014,5)
finish('MemorySprout','base centre, decorative')
begin()
for j in range(2):
 for i in range(2):box((-.5+i,0,-.25-.5*j),(1,1,.5),rng.choice(['ash','cool','stone']),.035)
finish('Foundation','top centre, 2 x 1 x 1 retaining course')
# Single mesh exports at the authored origin, without gameplay components.
if not test:
 for name,o in items.items():
  o.select_set(True);bpy.context.view_layer.objects.active=o
  bpy.ops.export_scene.fbx(filepath=str(root/'FBX'/(o.name+'.fbx')),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,bake_anim=False,use_triangles=True)
  o.select_set(False)
 (root/'modules.json').write_text(json.dumps(dict(colors_sRGB=palette,modules=spec),indent=2))
def place(n,x,y,z=0,a=0,scale=1):
 o=items[n].copy();demo.objects.link(o);o.location=(x,y,z);o.rotation_euler.z=a;o.scale=(scale,)*3
 return o
# A small staging study for the death memory. No fixed progression.
for i in range(-3,3):
 for j in range(-3,3):place('Paving_B' if (i+j)%4==0 else 'Paving_A',2*i+1,2*j+1,0,rng.randrange(4)*pi/2)
for i in range(4):place('InlayQuarter',0,0,0,i*pi/2)
for s in [-1,1]:
 for j in [-5,-3,3,5]:
  place('Parapet_Broken' if j==3 else 'Parapet',s*5.77,j,0,pi/2)
 for j in [-5,-3]:place('Parapet',j*s,5.76)
 for y in [-5.7,5.7]:place('Pier',s*5.7,y)
 place('Pier',s*2.38,5.66)
place('SplitArch',0,6)
place('BridgeArch',0,9)
place('Landing',0,14)
place('Steps',0,-8.5,-1)
place('Landing',0,-10.5,-1)
for i in range(-10,11):
 for x in [-7,-9,-11,-13,-15,-17,-19]:place('Millstream',x,2*i,-1.24)
place('MillWheel',-7.25,-.8,.65)
place('Sluice',-7.5,4,-1.24)
for x in [-10,-12,-14,-16,-18]:
 for h in [0,1]:place('Foundation',x,4,.74-h)
for i in range(12):place('PetalDrift',rng.choice([-1,1])*rng.uniform(3.8,5),rng.uniform(-5,5))
for x,y,z in [(-4.75,4.5,0),(1.1,14,0),(-1.6,-12,-1)]:
 place('PearTree',x,y,z,rng.random()*pi)
 for i in range(4):place('PetalDrift',x+rng.uniform(-.75,.75),y+rng.uniform(-.8,.8),z)
place('HarvestBasket',-3.8,3.4);place('FallenPears',-3.25,2.7)
place('NetworkBraid',5.46,-2,0,pi/2)
place('NetworkBraid',5.76,.7,.52,pi/2)
place('MemorySprout',4.96,2.6)
for i in range(16):
 o=place('EchoBlock',rng.uniform(6.7,10),rng.uniform(-6,10),rng.uniform(-3,1),rng.random(),rng.uniform(.42,1.25))
 o.rotation_euler.x=rng.uniform(-.45,.45)
for i in range(26):place('Grass',rng.choice([-1,1])*rng.uniform(4.85,5.42),rng.uniform(-5.7,5.7),0,rng.random()*6)
for i in range(6):
 for j in [-1,1]:
  for h in range(3):
   place('Foundation',i*2-5,5.5*j,-.32-h)
   if i in [1,2,3,4,5]:place('Foundation',5.5*j,i*2-6,-.32-h,pi/2)
# Kit display grid
order=['PearTree','SplitArch','MillWheel','BridgeArch','Sluice','Landing','BridgeDeck','Parapet','Parapet_Broken','Steps','Paving_A','Paving_B','Pier','Foundation','Millstream','NetworkBraid','EchoBlock','MemorySprout','HarvestBasket','FallenPears','InlayQuarter','Grass','PetalDrift']
for i,o in enumerate(items[n] for n in order):
 o.location=((i%5-2)*6,(2-i//5)*7,0)
 if o.name=='OC_NetworkBraid':o.location.x-=2
 if i<5:o.location.y+=2.8
 if o.name=='OC_MillWheel':o.rotation_euler.z=-.65
 if o.name=='OC_BridgeArch':o.rotation_euler.z=pi/2
 if o.name=='OC_InlayQuarter':o.location.x-=2
cam=bpy.data.objects.new('Orchard lens',bpy.data.cameras.new('Orchard lens'));studio.objects.link(cam);sc.camera=cam
sc.world=bpy.data.worlds.new('Lilac mist');sc.world.use_nodes=True
bg=sc.world.node_tree.nodes.get('Background');bg.inputs[0].default_value=(.48,.41,.64,1);bg.inputs[1].default_value=.85
sun=bpy.data.lights.new('Late sun','SUN');sun.energy=3.6;sun.angle=.14;sun.color=(1,.86,.68)
light=bpy.data.objects.new('Late sun',sun);studio.objects.link(light);light.rotation_euler=(.48,-.42,-.43)
sc.render.engine='CYCLES';sc.cycles.samples=3 if test else 12;sc.cycles.max_bounces=2;sc.cycles.use_denoising=True
sc.render.resolution_percentage=40 if test else 100
sc.view_settings.view_transform='AgX';sc.view_settings.look='AgX - Medium High Contrast'
def render(n,w,h,loc,aim,width):
 cam.location=loc;cam.rotation_euler=(V(aim)-V(loc)).to_track_quat('-Z','Y').to_euler()
 cam.data.type='ORTHO';cam.data.ortho_scale=width
 sc.render.resolution_x=w;sc.render.resolution_y=h
 sc.render.filepath=str(root/(n+'.png'))
 bpy.ops.render.render(write_still=True)
kit.hide_render=True
render('Crossing',1920,1080,(5,-19,23),(-.6,1.45,0),28)
kit.hide_render=False;demo.hide_render=True
bg.inputs[0].default_value=(.68,.64,.61,1)
render('Kit',1900,1600,(8,-36,32),(0,1,.4),40)
demo.hide_viewport=True
for a in bpy.context.screen.areas:
 if a.type=='VIEW_3D':
  sp=a.spaces.active;sp.region_3d.view_perspective='CAMERA';sp.overlay.show_overlays=False;sp.shading.color_type='MATERIAL';sp.shading.show_cavity=True
bpy.context.preferences.filepaths.save_version=0
if not test:bpy.ops.wm.save_as_mainfile(filepath=str(root/'OrchardCrossing.blend'))



