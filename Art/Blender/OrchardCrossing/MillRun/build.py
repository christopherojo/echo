"""Echo / Orchard Crossing and Mill Hare. Run in Blender 4.2 background mode. All dimensions in metres."""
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
palette=dict(enamel="f7e5c6",iron="433339",ruby="ff352e",core="b248ff",blue="47799b",lime="f4d8ac",red="ad5541",dawn='ffd785',ice='9ce8ed',violet='d6a1ff',meadow='899059',goldcloth='d6923a',cliff='615678',pearl='efe2cd',ink='48384c',lilac='a480c5',mist='dac0ee',faint='b7a6d6',ghost='c697ff',water='93dafa',tile='735168',plaster='d6a77f',chalk='c3ada4',stone='a08c92',pale='ac9898',cool='908293',ash='908481',joint='716769',
 brass='dca956',bright='ffe097',bronze='905a33',oak='935e40',wood='744636',bark='4c3330',
 moss='84904b',leaf='b1b94e',pear='ead069',bud='c4677c',bloom='ed939e',petal='ffc7be',
 root='412d45',vein='d3a1ff',river='4e969c',foam='bde0d9')
mats={}
for name,h in palette.items():
 m=bpy.data.materials.new('MH_'+name)
 rgb=[((int(h[i:i+2],16)/255+.055)/1.055)**2.4 for i in (0,2,4)]
 m.diffuse_color=(*rgb,1);m.use_nodes=True
 bs=m.node_tree.nodes.get('Principled BSDF')
 bs.inputs['Base Color'].default_value=m.diffuse_color
 bs.inputs['Roughness'].default_value=.76
 if name in ('brass','bronze','bright'):
  bs.inputs['Metallic'].default_value=.38;bs.inputs['Roughness'].default_value=.36
 if name in ('vein','ruby','core'):
  bs.inputs['Emission Color'].default_value=m.diffuse_color
  bs.inputs['Emission Strength'].default_value=2.5
 mats[name]=m
def col(n):
 c=bpy.data.collections.new(n);sc.collection.children.link(c);return c
kit=col('00   New modules')
demo=col('01   Crossing and mill')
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
 me=bpy.data.meshes.new('MH_'+name)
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
def arc(r,R,t,u,z,h,m,b=.012):
 prism(*[[(v*cos(a),v*sin(a),w) for v,a in [(r,t),(R,t),(R,u),(r,u)]] for w in [z,h]],m,b)
begin()
pole(0,0,-.48,.48,1.16,'pale',n=12)
for j in range(1,9):
 n=12*((j+1)//2+1)
 for i in range(n):
  a=tau*(i+.5*(j%2))/n
  arc(j+.11,j+1.11,a,a+tau/n,-.46,0,stone(),.014)
for i in range(64):
 a=i*pi/32
 arc(6.42,6.49,a,a+.097,.002,.016,'brass',0)
 if i%4==0:box((6.455*cos(a),6.455*sin(a),.018),(.19,.19,.025),'bright',.005,rz(a+pi/4))
end('Court')
begin()
for i in range(64):
 t=i*pi/32;u=t+pi/32
 if abs(cos(t+.049))<.23:continue
 arc(9.09,10.62,t,u,-.63,-.25,'river')
 arc(10.53,11.24,t,u,-1,.87,stone(),.04)
 arc(10.44,11.33,t,u,.87,1.04,'chalk')
 for j in range(3):
  a=t+.03*j
  ball((9.24*cos(a),9.24*sin(a),-.23),(.16,.1,.06),'foam')
 if i in [6,12,21,29,36,56]:
  for k in range(7):
   a=t+.014*k
   rod((10.72*cos(a),10.72*sin(a),1.09),(10.07*cos(a),10.07*sin(a),-.22),.093,'water',.135)
   ball((10*cos(a),10*sin(a),-.17),(.21,.19,.14),'foam')

end('Race')
begin()
for i in [-1,0,1]:
 x=i*.218
 prism(*[[(x-.11,y,.07),(x+.11,y,.07),(x+.095,y,.23),(x,y,.68 if not i else .41),(x-.095,y,.23)] for y in [-.07,.07]],'brass',.017)
box((0,0,.09),(.74,.21,.131),'bright')
ball((0,-.085,.25),(.07,.048,.093),'ruby',2)
end('Shard')
for n,o in items.items():
 o.data.transform(turn);export([o],root/'FBX'/(o.name+'.fbx'));o.data.transform(turn.inverted())
lib={'MH_'+n:o for n,o in items.items()}
with bpy.data.libraries.load(str(root.parent/'OrchardCrossing.blend')) as (src,dst):
 names=['OC_'+k for k in 'Paving_A Paving_B Parapet Parapet_Broken PearTree Grass FallenPears HarvestBasket Millstream MillWheel'.split()]
 assert set(names)<=set(src.objects)
 dst.objects=names[:]
lib.update(zip(names,dst.objects))
placements=[]
def put(key,x,y,z=0,a=0):
 o=bpy.data.objects.new(key,lib[key].data);demo.objects.link(o)
 o.location=(x,y,z);o.rotation_euler.z=a
 placements.append(dict(module=key,position=[x,z,y],yaw=-math.degrees(a)))
 return o
def tile(x,y,h=0):put(rng.choice(['OC_Paving_A','OC_Paving_B']),x,y,h,rng.randrange(4)*pi/2)
for y in range(153,173,2):
 for x in range(8,19,2):tile(x,y)
 for s in [-1,1]:
  put('OC_Parapet' if y%6!=1 else 'OC_Parapet_Broken',13+s*5.84,y,0,pi/2)
  put('OC_Grass',13+s*5.22,y)
  if s==1 and 159<=y<=167:
   for x in [20,22]:put('OC_Millstream',x,y,-.42)
  else:
   for d in [7,9]:tile(13+s*d,y,.52)
   if y%4==1:put('OC_PearTree',13+s*7.75,y,.52,rng.random()*pi)
  if y%6==1:put('OC_FallenPears',13+s*4.85,y)
for x in [8.6,17.3]:put('OC_HarvestBasket',x,154)
for y in [173,175,193,195,197]:
 for x in [12,14]:tile(x,y,-.035 if y in [175,193] else 0)
for x in [8,10,16,18]:put('OC_Parapet',x,171.82)
put('MH_Court',13,184);put('MH_Race',13,184)
for x,y,z in [(21,163,1.3),(21.58,189,1.37)]:
 put('OC_MillWheel',x,y,z)
for i in range(16):
 a=i*pi/8
 if abs(cos(a))>.35:put('OC_PearTree',13+12*cos(a),184+12*sin(a),-.7)
bpy.context.view_layer.update()
for o in demo.objects:o.matrix_world=turn@o.matrix_world
bpy.context.view_layer.update();export(demo.objects,root/'MillRun.fbx')
for o in demo.objects:o.matrix_world=turn.inverted()@o.matrix_world
bpy.context.view_layer.update()
kit.hide_render=kit.hide_viewport=True
(root/'modules.json').write_text(json.dumps(dict(unity=placements,modules=spec,palette=palette),indent=2))
actors=col('02   Mill Hare')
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
 return rig,body
start();bone('Root',(0,0,0))
ball((0,.01,1.23),(.59,1.34,.51),'iron',2)
for j in range(4):
 y=-.69+j*.434
 ball((0,y,1.33),(.684-.043*j,.51,.583-.044*j),'enamel',2)
 rod((0,y-.23,1.88-.042*j),(0,y+.23,1.84-.042*j),.076,'brass')
ball((0,1.35,1.27),(.26,.34,.28),'enamel',2)
bone('Body',(0,0,1.22),'Root')
ball((0,-1.38,1.45),(.503,.623,.488),'iron',2)
ball((0,-1.54,1.58),(.51,.611,.402),'enamel',2)
rod((0,-1.53,1.45),(0,-2.197,1.29),.427,'enamel',.139,8,.026)
ball((0,-2.21,1.29),(.12,.075,.073),'iron')
for s in [-1,1]:
 rod((.397*s,-1.57,1.63),(.26*s,-2.028,1.46),.135,'iron',.065)
 ball((.39*s,-1.854,1.528),(.083,.139,.084),'ruby',2)
 rod((.44*s,-1.39,1.41),(.42*s,-1.88,1.29),.122,'chalk',.078)
bone('Head',(0,-1.01,1.49),'Body')
for s,tag in [(-1,'L'),(1,'R')]:
 p=V((s*.27,-1.29,1.836))
 ball(p,(.181,)*3,'bronze',2)
 for width,dy,mat in [(.19,0,'iron'),(.151,-.061,'brass'),(.071,-.093,'bright')]:
  coords=[(-.075,0),(-width,.51),(-width*.56,1.32),(0,1.86),(width*.56,1.32),(width,.51),(.075,0)]
  prism(*[[p+V((x+s*.137*h,y+.234*h,h)) for x,h in coords] for y in [dy-.045,dy+.045]],mat,.019)
 bone('Ear'+tag,p,'Head')
 for rear,kind in [(False,'Fore'),(True,'Hind')]:
  a=V((s*.62,.94 if rear else -.78,1.22))
  k=V((s*.72,.31 if rear else -.47,.746))
  foot=V((s*.75,1.13 if rear else -1.16,.19))
  r=.555 if rear else .39
  ball(a,(.335,r,r),'enamel',2)
  for off,rad,m in [(.19,.77,'iron'),(.29,.61,'bronze'),(.347,.5,'iron'),(.375,.335,'core' if rear else 'chalk')]:
   rod(a+V((s*off,0,0)),a+V((s*(off+.056),0,0)),rad*r,m,n=16,b=.012)
  rod(a,k,.29 if rear else .212,'chalk',.15)
  ball(k,(.185,)*3,'bronze',2)
  bone(kind+tag,a,'Body')
  rod(k,foot,.14,'iron',.11)
  rod(k.lerp(foot,.19),k.lerp(foot,.72),.161,'bronze',.12)
  ball(foot,(.142,)*3,'iron')
  bone(kind+'Shin'+tag,k,kind+tag)
  for j in [-1,0,1]:
   box(foot+V((j*.125,-.148,-.07)),(.117,.539,.203),'iron',.04)
   box(foot+V((j*.125,-.38,-.083)),(.109,.156,.139),'brass',.03)
  bone(kind+'Paw'+tag,foot,kind+'Shin'+tag)
rig,body=bind('MillHare',None,None,None)
rig.animation_data_create()
# body height, pitch, ear sweep, head pitch, fore, hind, fore shin, hind shin
idle=(0,0,.32,0,0,0,0,0)
coil=(-.35,.11,1.24,.17,.54,-.44,-.89,.87)
flight=(.38,.04,1.21,.13,-1.54,1.67,1.14,-.89)
hit=(-.46,.14,1.36,.16,.63,-.51,-1.09,1.03)
deflated=(-.64,.15,1.51,.24,.82,-.71,-1.45,1.3)
clips={'Idle':[(0,idle),(20,(.041,-.014,.16,-.068,0,0,0,0)),(40,idle)],
 'Tell':[(0,idle),(7,(-.035,0,.055,-.11,0,0,0,0)),(21,coil),(30,coil)],
 'Leap':[(0,coil),(5,(.18,-.17,1.29,-.085,-.94,.98,.48,-.62)),(10,flight),(16,flight),(21,(.13,.16,1.16,.06,-.54,.79,.38,-.13)),(24,idle)],
 'Recover':[(0,idle),(4,hit),(10,coil),(18,hit),(34,coil),(44,idle)],
 'Defeat':[(0,idle),(6,(.14,-.17,.23,-.14,0,0,0,0)),(18,deflated),(24,hit),(35,deflated),(50,deflated)]}
clips['BackKick']=[(0,idle),(9,(-.19,.12,.05,.06,0,0,0,0)),
 (17,(-.12,.24,.05,-.13,0,-.33,0,.95)),
 (22,(.06,.31,.54,-.15,0,2.05,0,-1.66)),
 (25,(.04,.29,.6,-.12,0,2.01,0,-1.62)),
 (31,(-.12,.13,.4,-.05,0,.28,0,.03)),(38,coil),(54,idle)]
for name,keys in clips.items():
 act=bpy.data.actions.new(name);act.use_fake_user=True;rig.animation_data.action=act
 for t,(h,tilt,ear,head,front,back,shin,hock) in keys:
  p=rig.pose.bones
  for b in p:
   b.rotation_mode='XYZ';b.rotation_euler=(0,0,0);b.location=(0,0,0)
  p['Body'].location.y=h;p['Body'].rotation_euler.x=tilt;p['Head'].rotation_euler.x=head
  for tag in ['L','R']:
   p['Ear'+tag].rotation_euler.x=-ear
   for kind,a,c,y in [('Fore',front,shin,-1.16),('Hind',back,hock,1.13)]:
    p[kind+tag].rotation_euler.x=a
    p[kind+'Shin'+tag].rotation_euler.x=c
    p[kind+'Paw'+tag].rotation_euler.x=-tilt-a-c
  bpy.context.view_layer.update()
  if name!='Leap' or t in [0,24]:
   for tag in ['L','R']:
    for kind,y in [('Fore',-1.16),('Hind',1.13)]:
     if name=='BackKick' and kind=='Hind' and 17<=t<=31:
      p['HindPaw'+tag].rotation_euler.x=-1.65 if t in [22,25] else -.35
      continue
     paw=p[kind+'Paw'+tag]
     # Solve two-link stance in the sagittal plane, keeping toes planted.
     a=p[kind+tag];b=p[kind+'Shin'+tag]
     v=V((a.head.x,y,.19))-a.head
     l1=(b.bone.head_local-a.bone.head_local).yz.length
     l2=(paw.bone.head_local-b.bone.head_local).yz.length
     d=v.length
     side=1 if kind=='Fore' else -1
     phi=math.atan2(v.y,-v.z)
     def ang(l,r):return math.acos(max(-1,min(1,(l*l+d*d-r*r)/(2*l*d))))
     def rest(x,z):
      e=z.bone.head_local-x.bone.head_local
      return math.atan2(e.y,-e.z)
     a.rotation_euler.x=phi+side*ang(l1,l2)-rest(a,b)-tilt
     b.rotation_euler.x=phi-side*ang(l2,l1)-rest(b,paw)-tilt-a.rotation_euler.x
     paw.rotation_euler.x=-tilt-a.rotation_euler.x-b.rotation_euler.x
  for b in p:
   for prop in ['location','rotation_euler']:b.keyframe_insert(prop,frame=t+1)
 for fc in act.fcurves:
  for k in fc.keyframe_points:k.interpolation='LINEAR'
sc.frame_end=51;sc.frame_set(1)
bpy.ops.object.select_all(action='DESELECT')
body.select_set(True);rig.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(root/'Actors/MillHare.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},add_leaf_bones=False,axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0)
(root/'takes.json').write_text(json.dumps(dict(fps=30,bones=list(bones),durations={k:v[-1][0] for k,v in clips.items()}),indent=2))
rig.location=(13,184,0)
sc.world=bpy.data.worlds.new('Mist');sc.world.color=(.52,.42,.72)
sun=bpy.data.objects.new('Sun',bpy.data.lights.new('Sun','SUN'));studio.objects.link(sun)
sun.rotation_euler=(.64,-.62,-.5);sun.data.energy=3.4;sun.data.angle=.15;sun.data.color=(1,.83,.64)
sc.render.engine='CYCLES';sc.cycles.samples=4;sc.cycles.max_bounces=2;sc.cycles.use_denoising=True
sc.render.resolution_x=1440;sc.render.resolution_y=810;sc.render.resolution_percentage=100
for name,pos,aim,take,frame,h in [('Kick',(18,187,2.7),(13,184,1.43),'BackKick',23,0),('Hare',(16.7,179.6,2.74),(13,183.65,1.62),'Idle',1,0),('Crossing',(13,151,10),(13,164,0),'Tell',26,0),('Mill',(13,168,13),(13,184,0),'Leap',13,1.9)]:
 rig.animation_data.action=bpy.data.actions[take];sc.frame_set(frame);rig.location.z=h
 cam=bpy.data.objects.new(name,bpy.data.cameras.new(name));studio.objects.link(cam)
 cam.location=pos;cam.data.lens=24 if name=="Hare" else 29;cam.rotation_euler=(V(aim)-V(pos)).to_track_quat('-Z','Y').to_euler()
 sc.camera=cam;sc.render.filepath=str(root/(name+'.png'))
 bpy.ops.render.render(write_still=True)
rig.location.z=0;rig.animation_data.action=bpy.data.actions['Idle'];sc.frame_set(1);sc.frame_end=41
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'MillRun.blend'),compress=True)
