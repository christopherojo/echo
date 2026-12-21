"""Original Echo Guard sculpture. Blender 4.2, factory startup, run with -b -P build.py."""
import bpy, math, os, sys
from math import sin,cos,pi
from mathutils import Vector as V
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.unit_settings.system='METRIC'
scene.unit_settings.scale_length=.01
out=os.path.dirname(os.path.abspath(__file__))
def collection(name):
 c=bpy.data.collections.new(name);scene.collection.children.link(c);return c
hero=collection('01   /   Echo Guard')
blade=collection('02   /   Shard blade')
target=hero
def paint(name,h,metal=0):
 m=bpy.data.materials.new(name);rgb=[(int(h[i:i+2],16)/255)**2.2 for i in (0,2,4)]
 m.diffuse_color=(*rgb,1);m.use_nodes=True
 b=m.node_tree.nodes.get('Principled BSDF');b.inputs['Base Color'].default_value=m.diffuse_color
 b.inputs['Metallic'].default_value=metal;b.inputs['Roughness'].default_value=.63
 return m
cloth=paint('Sun faded linen','e6d1bd');fold=paint('Fold shade','c2a897')
shirt=paint('Tunic','d7c2b1');mask=paint('Porcelain','fff1dd')
void=paint('Hood lining','2c2226');dark=paint('Coal linen','493c3b')
red=paint('Madder','ad413b');scarlet=paint('Sash light','c35244');wine=paint('Sash shade','752c2b')
skin=paint('Skin','bc896a');wrap=paint('Bindings','e0c5ac');leather=paint('Cordovan','533831')
gold=paint('Old brass','dba657',.42);rim=paint('Antique edge','916030',.4)
edge=paint('Honed edge','fff8e6');glow=paint('Echo amber','ffbd47')
p=glow.node_tree.nodes.get('Principled BSDF');p.inputs['Emission Color'].default_value=(1,.47,.05,1);p.inputs['Emission Strength'].default_value=2
def mesh(n,v,f,m,bevel=0):
 data=bpy.data.meshes.new(n);data.from_pydata(v,[],f);data.update()
 o=bpy.data.objects.new(n,data);target.objects.link(o);data.materials.append(m)
 if bevel:
  b=o.modifiers.new('Soft edges','BEVEL');b.width=bevel;b.segments=1
 return o
def rows(n,r,m,cap=True,b=0):
 k=len(r[0]);v=sum(r,[]);f=[]
 for j in range(len(r)-1):
  for i in range(k):
   a=j*k+i;c=j*k+(i+1)%k;f.append((a,c,c+k,a+k))
 if cap:f+=[tuple(range(k-1,-1,-1)),tuple(range(len(v)-k,len(v)))]
 return mesh(n,v,f,m,b)
def loft(n,m,L,k=12,b=0):
 return rows(n,[[(x+w*sin(i*2*pi/k),y-d*cos(i*2*pi/k),z) for i in range(k)] for z,x,y,w,d in L],m,True,b)
def tube(n,m,a,c,r,t=None,k=10,b=0):
 a,c=V(a),V(c);w=(c-a).normalized();u=w.orthogonal().normalized();v=w.cross(u)
 return rows(n,[[pt+rad*(u*cos(i*2*pi/k)+v*sin(i*2*pi/k)) for i in range(k)] for pt,rad in [(a,r),(c,t if t!=None else r)]],m,True,b)
def line(n,m,pts,r):
 for a,c in zip(pts,pts[1:]):tube(n,m,a,c,r,k=6)
def box(n,m,loc,size,b=0):
 x,y,z=loc;w,d,h=[s/2 for s in size]
 return rows(n,[[(x+i*w,y+j*d,z+l*h) for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]] for l in [-1,1]],m,True,b)
def patch(n,m,pts,thick=.45):
 o=mesh(n,pts,[tuple(range(len(pts)))],m);o.modifiers.new('Thickness','SOLIDIFY').thickness=thick;return o
def strip(n,m,grid,thick=.5):
 k=len(grid[0]);faces=[]
 for j in range(len(grid)-1):
  for i in range(k-1):
   a=j*k+i;faces.append((a,a+1,a+k+1,a+k))
 o=mesh(n,sum(grid,[]),faces,m);o.modifiers.new('Cloth edge','SOLIDIFY').thickness=thick;return o
loft('Sleeveless tunic',shirt,[(85,0,0,16,11),(99,0,0,15,10),(103,0,0,17.9,11.8),(106,0,0,16.2,11),(112,0,0,17,10.4),(121,0,0,21,12),(127,0,0,23,10),(132,0,0,10,8)])
loft('Trousers waist',dark,[(78,0,0,16,10),(87,0,0,19,12),(96,0,0,16,10)])
for s in [-1,1]:
 def L(n,m,ls,k=12,b=0):return loft(n,m,[(z,s*x,y,w,d) for z,x,y,w,d in ls],k,b)
 rings=[]
 for z,x,y,w,h,amp,tilt in [(36,16,0,7,7,.15,0),(39,16,0,8,8,.75,0),(42,16,0,10,10,1,-1),(48,16,-1,13,13,.75,2),(53,16,-1,14.1,15,.4,3),(63,14,0,12.4,13,.62,-3),(76,12,0,10.9,12,.8,1),(87,10,0,10,11,.66,-1),(94,9,0,8,9,.2,0)]:
  row=[]
  for j in range(16):
   t=j*pi/8
   f=amp*(cos(5*t+.06*z)+.37*cos(7*t+s))
   row.append((s*(x+(w+f)*sin(t)),y-(h+f)*cos(t),z+tilt*sin(t+.5*s)+amp*sin(4*t)))
  rings.append(row)
 rows('Gathered trousers',rings,dark)
 L('Shin',fold,[(6,16,0,4.4,4.4),(34,16,0,5.5,5.5)])
 for i in range(6):
  z=8+4*i;r=4.8+i*.26
  rows('Shin wrap',[[(s*16+rr*sin(a),-rr*cos(a),zz+1.6*sin(a)*s) for a in [q*pi/6 for q in range(12)]] for rr,zz in [(r,z),(r+.46,z+4.45)]],wrap,True,.24)
 
 L('Greave strap',rim,[(30,16,0,7.6,7.6),(39,16,0,8,8)],12,.55)
 L('Brass cuff',gold,[(31,16,0,7.9,7.9),(38,16,0,8.3,8.3)],12,.4)
 for j in [-1,1]:tube('Stud',gold,(s*16+3*j,-7,34.5),(s*16+3*j,-8.5,34.5),1.45,1.1)
 L('Sandal sole',leather,[(0,16,-3,6.7,12),(2.5,16,-3,7,12.3)],12,.45)
 L('Foot',skin,[(2,16,-3,6.3,11),(5,16,-3,6.1,10),(10,16,0,4.7,5.7)])
 for i in range(5):
  x=16+(i-2)*2.15;box('Toe',skin,(s*x,-11.6+i*.35,3.95),(2.25,5,3.7-i*.22),.8)
 L('Instep binding',wrap,[(4.5,16,-4,6.4,6.7),(8.5,16,-2,5.5,6.8),(10,16,0,4.7,5.4)])
 box('Sandal band',leather,(s*16,-9.2,5.4),(12,3,2.5),1)
 for j in [-1,1]:box('Sandal side',leather,(s*16+j*5.7,-8.6,4),(1.4,3,5),.55)
 # Elbow, biceps and wrist follow the relaxed line of the hand.
 L('Upper arm',skin,[(98,37,0,4.5,4.7),(102,35,0,5.1,5.3),(107,31,0,5.65,5.9),(114,25,0,5.1,5.1),(120,20,0,4,4.1),(124,18,0,3.2,4)])
 a=V((s*34,0,104));d=V((s*13,-2,-21))
 tube('Forearm',fold,a,a+d,5.1,3.25)
 u=V((s*.857,0,.514));v=V((0,1,0))
 for i in range(7):
  t=i/7;r=[5.55,5.95,5.8,5.45,5.05,4.6,4][i]
  rings=[]
  for dt,dr in [(0,-.25),(.018,.1),(.16,-.18),(.176,-.45)]:
   rings.append([a+d*(t+dt+.044*sin(h+i*.95))+(r+dr)*(u*cos(h)+v*sin(h)) for h in [j*pi/6 for j in range(12)]])
  rows('Linen winding',rings,wrap if i%3 else shirt)
 # Tapered palm. Local X runs along the row of knuckles, Y faces out.
 def hand(x,y,z):
  return V((s*(49.6+.74*x+.67*y+.25*(78-z)),-2+.67*x-.74*y,z))
 def digit(name,path):
  rings=[]
  for x,y,z,w,h in path:
   rings.append([hand(x+w*cos(t),y+h*sin(t),z) for t in [j*pi/4 for j in range(8)]])
  obj=rows(name,rings,skin)
  if s==-1:obj['grip_part']=name
 digit('Palm',[(0,0,85,3.3,3.1),(0,0,82,3.65,2.6),(-.15,0,79,4.6,2.55),(0,.2,76,4.65,2),(0,.15,74.9,4.15,1.5)])
 for i in range(4):
  x=(i-1.5)*2.2;l=[7.4,8,7.45,6][i];w=[1.16,1.19,1.1,.94][i]
  digit(['Index','Middle','Ring','Little'][i],[(x*(1+.16*t),y-i*.14,76.25-l*t,w*r,w*r*1.12) for t,y,r in [(0,.45,1.04),(.18,.56,1),(.45,.26,.91),(.55,.03,.93),(.78,-.84,.82),(.95,-1.92,.74),(1,-2.22,.46)]])
 digit('Thumb',[(-2,-.35,81,1.9,1.65),(-3.7,-.9,79,1.95,1.7),(-5.4,-1.7,76,1.54,1.48),(-5.8,-2.3,74,1.3,1.22),(-5.5,-3.05,72.9,1.14,1.1),(-5.4,-3.15,72.5,.73,.7)])

# Bias-cut belt folds converge at a tucked knot.
for j in range(3):
 rings=[]
 for t,dr in [(0,-.3),(.2,.5),(.82,.25),(1,-.6)]:
  row=[]
  for i in range(24):
   a=i*pi/12
   z=88+j*3.7+5.7*t+(1.9-j*1.6)*sin(a)+.65*cos(3*a+j)+.4*sin(5*a)
   row.append(((18.5+dr)*sin(a),-(13.2+dr)*cos(a),z))
  rings.append(row)
 rows('Tucked sash',rings,[wine,red,scarlet][j])
for s in [-1,1]:
 grid=[]
 for j,(x,y,z,w) in enumerate([(1,-15,96,3),(2,-17,90,3.4),(3,-17,84,3.8),(4,-16,75+s*3,3.4),(5,-17,67+s*5,3.6)]):
  grid.append([(3+s*(x+w*t)+sin(j*1.5),y+.7*cos(t*4+j*.55),z+(t*2-(1-abs(t))*2 if j==4 else t)) for t in [-1,-.5,0,.5,1]])
 strip('Sash tails',red,grid,.65)
loft('Knot',red,[(90,4,-14,3,3),(92,3,-15,5,3.5),(97,2,-15,5.4,3.8),(100,3,-14,4,3)],8)
tube('Knot overlap',scarlet,(-.5,-17,98),(5,-18,92),1.6,1.45,8,.4)
# One continuous shoulder layer. Narrow front, deeper scalloped back.
def mantle(a,t):
 width=16+13*t
 depth=11+3*t
 drop=15+2*cos(a)+1.05*sin(a*3)+.55*cos(a*5)
 return ((width+.95*t*sin(7*a))*sin(a),-(depth+.85*t*sin(9*a))*cos(a),134-t*drop)
rings=[]
for t in [1,.78,.4,0]:
 row=[]
 for j in range(40):
  a=j*pi/20
  x,y,z=mantle(a,t)
  row.append((x,y,z+(1.8*sin(11*a)+1.6*cos(7*a)-2*(j in [3,8,17,33]))*t**5))
 rings.append(row)
o=rows('Scalloped capelet',rings,cloth,False);o.modifiers.new('Edge','SOLIDIFY').thickness=.65
 # Sculpted diagonal cowl ridges
for j in range(3):
 rings=[]
 for h,w,d in [(0,16,14),(2,20.5,18.2),(5,19.8,17.6),(7,16,14.5)]:
  row=[]
  for i in range(24):
   a=i*pi/12
   z=119+4.4*j+h+2*(1-cos(a))+3.3*abs(sin(a))+(3 if j%2 else -3)*sin(a)*(.9+.6*cos(a))
   row.append(((w+.7*cos(4*a+j))*sin(a),-(d+.55*sin(5*a+j))*cos(a),z))
  rings.append(row)
 rows('Cowl fold',rings,cloth if j!=1 else shirt,False)
# Irregular flared mantle with real negative spaces.
hem=[100,94,97,90,91,83,79,91,88,81,76,80,78,72,69,76,74,82,79,84,81,78,87,91,89,98,94,102,104]
grid=[]
ts=[0,.18,.32,.43,.5,.58,.69,.79,.87,.94,1]
for i,t in enumerate(ts):
 row=[]
 for j,z in enumerate(hem):
  a=j/14-1
  f=sin(a*11+t*1.2)+.42*cos(a*19-t*1.4)
  x=a*(16+14*t)+sin(4*t)*1.4+sin(9*a)*t
  y=13.7+12*t+1.6*sin(t*pi)-a*a*8+f*(1+2*t)
  height=129-49*t+(z-80)*t**1.65+1.35*t*f
  row.append((x,y,height))
 grid.append(row)
for i,j in [(4,3),(6,20),(3,24),(7,10)]:
 for di,dj,dx,dz in [(0,0,.6,1),(0,1,-.35,-.45),(1,0,.1,.8),(1,1,-.5,-.7)]:
  x,y,z=grid[i+di][j+dj];grid[i+di][j+dj]=(x+dx,y,z+dz)
k=len(hem);faces=[]
for i in range(len(ts)-1):
 for j in range(k-1):
  if (i,j) in [(4,3),(5,3),(6,20),(3,24),(7,10)]:continue
  a=i*k+j;faces.append((a,a+1,a+1+k,a+k))
o=mesh('Weathered cloak',sum(grid,[]),faces,cloth)
o.modifiers.new('Worn edge','SOLIDIFY').thickness=.55

# hood opening in XZ, y recedes toward back
shape=[(0,169),(9,167),(14.5,161),(16,153),(18,145),(17,141),(10,135),(0,133),(-10,135),(-17,141),(-18,145),(-16,153),(-14,161),(-10,167)]
def ring(y,w,h,z=151):
 return [(x*w,y+.24*abs(x),z+(v-151)*h) for x,v in shape]
rows('Rounded hood',[ring(-19.5,.85,.89),ring(-21,.94,.96),ring(-18,1,1),ring(-5,1.04,1.03),ring(6,.99,.98),ring(13,.82,.76),ring(17,.49,.49),ring(18,.004,.004)],cloth,False)
rows('Dark lining',[ring(-19.5,.85,.89),ring(-10,.96,.97),ring(3,.65,.75)],void,False)

patch('Interior',void,ring(3,.67,.78))
# faceted porcelain
loft('Cracked mask',mask,[(134,0,-11,.6,1),(137,0,-10,5.4,5),(143,0,-10,11,7),(151,0,-10,12.4,8),(157,0,-10,11.2,7),(163,0,-9,6,5),(165,0,-8,1,2)],12)
for s in [-1,1]:
 for m,scale,dy in [(void,1,0),(glow,.67,-.19)]:
  pts=[]
  for x,z in [(2.6,149),(5.8,148.7),(7.6,149.4),(8.7,152),(5.5,151.6)]:
   x=5.7+(x-5.7)*scale
   pts.append((s*x,-18.9+x*.30+dy,150+(z-150)*scale))
  patch('Eye',m,pts,.15)
line('Fracture',leather,[(-1,-17.6,160),(0,-18,155),(-.8,-18.3,152),(1,-18.1,148),(.3,-17.6,145),(1.4,-17.2,143),(-2,-16.4,140),(-2.6,-15,138)],.19)
# greatsword along local X
target=blade
tube('Grip',leather,(0,0,0),(31,0,0),3.7,k=10)
for i in range(6):tube('Grip wrap',leather,(3+i*4,0,0),(7+i*4,0,0),4,b=.4)
tube('Pommel',gold,(-4,0,0),(3,0,0),5,5.5,8,.9)
box('Guard',gold,(30,0,0),(6,10,26),1.4)
tube('Guard stud',rim,(30,-5.1,0),(30,-6,0),2.7,2.2)
def extrude(n,m,poly,d,b):
 return rows(n,[[(x,y,z) for x,z in poly] for y in [-d,d]],m,True,b)
extrude('Wing',gold,[(27,-12),(31,-13),(36,-4),(37,0),(32,13),(27,13)],5.1,.45)
extrude('Ivory blade',cloth,[(31,-9),(126,-9),(112,9),(31,9)],2.8,.65)
extrude('Cutting edge',edge,[(31,-9),(126,-9),(123,-5),(31,-5)],2.9,.25)
for x in [54,84]:
 box('Brace',gold,(x,0,0),(5.2,7.9,20),.6)
 for s in [-1,1]:
  tube('Rivet',rim,(x,-4,6*s),(x,-5,6*s),1.5,1.3)
 line('Break',dark,[(x+6,-3,9),(x+3,-3,3),(x+4,-3,1),(x-4,-3,-5),(x-5,-3,-9)],.22)
for x in [54,84]:
 for s in [-1,1]:tube('Back stud',rim,(x,4,6*s),(x,5,6*s),1.5,1.3)
 line('Reverse break',dark,[(x+6,3,9),(x+3,3,3),(x+4,3,1),(x-4,3,-5),(x-5,3,-9)],.22)
tube('Guard stud',rim,(30,5.1,0),(30,6,0),2.7,2.2)
# correct outward normals and centre pivots
import bmesh
for o in list(hero.objects)+list(blade.objects):
 bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(o.data);bm.free()
for group in [hero,blade]:
 for o in group.objects:
  c=sum((p.co for p in o.data.vertices),V())/len(o.data.vertices)
  for p in o.data.vertices:p.co-=c
  o.location=c


studio=collection('03   /   Turnaround')
def instance(n,loc,angle):
 o=bpy.data.objects.new(n,None);studio.objects.link(o);o.instance_type='COLLECTION';o.instance_collection=hero;o.location=loc;o.rotation_euler.z=angle
instance('Profile',(0,0,0),pi/2);instance('Back',(114,0,0),pi)
def parent_group(col,name,loc):
 root=bpy.data.objects.new(name,None);col.objects.link(root);root.empty_display_type='CIRCLE';root.empty_display_size=10
 for o in list(col.objects):
  if o!=root:o.parent=root
 root.location=loc;return root
swordroot=parent_group(blade,'Sword | grip',(-61,0,-18))
guardroot=parent_group(hero,'Guard | move here',(-114,0,0))
hero.instance_offset=(-114,0,0)
cam=bpy.data.objects.new('Front',bpy.data.cameras.new('Front'));studio.objects.link(cam)
cam.data.type='ORTHO';cam.location=(0,-550,70);cam.rotation_euler=(pi/2,0,0);cam.data.ortho_scale=360
scene.camera=cam
scene.world=bpy.data.worlds.new('Studio');scene.world.color=(.48,.45,.44)
scene.render.engine='BLENDER_WORKBENCH'
sh=scene.display.shading;sh.light='STUDIO';sh.studio_light='paint.sl';sh.color_type='MATERIAL';sh.show_specular_highlight=False;sh.show_cavity=True;sh.cavity_type='WORLD';sh.curvature_ridge_factor=.6;sh.show_object_outline=True;sh.object_outline_color=(.055,.04,.045)
scene.view_settings.view_transform='Standard'
scene.render.resolution_x=1800;scene.render.resolution_y=1080;scene.render.resolution_percentage=60 if '--test' in sys.argv else 100
scene.render.filepath=os.path.join(out,'turnaround.png')
scene.render.film_transparent=False
for area in bpy.context.screen.areas:
 if area.type=='VIEW_3D':
  sp=area.spaces.active;sp.region_3d.view_perspective='CAMERA';sp.overlay.show_overlays=False;sp.shading.color_type='MATERIAL';sp.shading.studio_light='paint.sl';sp.shading.show_cavity=True;sp.region_3d.view_camera_zoom=10;sp.shading.show_specular_highlight=False;sp.shading.show_object_outline=True
bpy.context.preferences.filepaths.save_version=0
if '--test' not in sys.argv:bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'EchoGuard.blend'))
bpy.ops.render.render(write_still=True)




for o in studio.objects:
 if o.type=='EMPTY':o.hide_render=True;o.hide_viewport=True
guardroot.location=(0,0,0)
from mathutils import Euler
swordroot.rotation_euler=Euler((.23,.46,-1.96),'XYZ')
axis=swordroot.rotation_euler.to_matrix()@V((1,0,0))
centre=V((-47.5,-3,75.3))
swordroot.location=centre-axis*15
# Shape keys close the relaxed fingers around the cylindrical grip.
u=V((-1,0,0));u=(u-axis*u.dot(axis)).normalized();v=u.cross(axis)
for obj in hero.objects:
 part=obj.get('grip_part')
 if not part or part=='Palm':continue
 obj.shape_key_add(name='Relaxed')
 key=obj.shape_key_add(name='Hold blade')
 for j,pnt in enumerate(key.data):
  ring=j//8;theta=(j%8)*pi/4
  if part=='Thumb':
   if ring<2:continue
   angle=[0,0,1.08,1.56,1.98,2.12][ring]
   along=3.4-ring*.22
   r=[0,0,1.55,1.42,1.18,.75][ring]
  else:
   if ring==0:continue
   angle=[0,-.04,-.42,-.66,-1.12,-1.57,-1.84][ring]
   along=(1.5-['Index','Middle','Ring','Little'].index(part))*2.22
   r=[1,1.15,1.09,1.04,.99,.85,.52][ring]
  pnt.co=centre+axis*(along+r*cos(theta))+(u*cos(angle)+v*sin(angle))*(4.8+r*sin(theta))-obj.location
 key.value=1

cam.location=(265,-490,240)
cam.rotation_euler=(V((-17,-15,83))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.ortho_scale=225
scene.render.resolution_x=1300;scene.render.resolution_y=1300
scene.render.filepath=os.path.join(out,'three-quarter.png')
bpy.ops.render.render(write_still=True)










if '--test' not in sys.argv:bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'EchoGuard-Grip.blend'))
