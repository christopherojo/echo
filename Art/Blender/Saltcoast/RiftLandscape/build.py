"""Echo / Saltcoast headland. Run in Blender 4.2 background mode. All dimensions in metres."""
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
import numpy as np
# x, north, elevation, radius of level ground
routes={
'landing':[(0,0,3,11),(3,24,4,7),(29,46,8,9),(28,67,9,15),(6,81,10,7),(-34,68,12,9),(-56,81,13,7),(-52,110,14,14)],
'west':[(-52,110,14,14),(-86,123,10,8),(-118,107,6,11),(-149,125,2,8),(-156,157,1,16),(-131,182,2,8),(-103,177,5,7),(-98,213,9,14),(-74,228,12,8),(-48,209,14,7),(-52,175,14,14)],
'east':[(-52,110,14,14),(-13,119,17,7),(16,137,22,13),(52,113,27,7),(87,124,29,15),(110,162,32,9),(84,190,33,16),(53,176,30,7),(24,203,25,10),(-7,207,21,7),(-22,177,17,7),(-52,175,14,14)],
'headland':[(-52,175,14,14),(-44,199,14,7),(-19,232,14,9),(19,244,13,14),(49,226,12,7),(87,236,9,8),(94,265,7,15),(64,285,6,8),(23,277,6,8),(-5,301,3,11),(0,332,.55,10)],
'lookout':[(28,67,9,15),(62,60,12,7),(78,40,16,10)],
'cave':[(-156,157,1,16),(-185,164,2,7),(-196,188,4,10)]}
# Broader islands and wind-cut cliffs around the authored ridge and basin paths.
X,Y=np.meshgrid(np.arange(-244,174,2.),np.arange(-42,382,2.))
H=X*0;D=H+999;W=H.copy()
lines={}
for name,points in routes.items():
 line=[]
 for a,b in zip(points,points[1:]):
  l=math.dist(a[:2],b[:2])
  for f in range(math.ceil(l)):
   u=f/math.ceil(l)
   line.append([q+(r-q)*u for q,r in zip(a,b)])
  dx,dy=b[0]-a[0],b[1]-a[1]
  t=np.clip(((X-a[0])*dx+(Y-a[1])*dy)/(l*l),0,1)
  d=np.hypot(X-a[0]-t*dx,Y-a[1]-t*dy)
  closer=d<D
  H=np.where(closer,a[2]+(b[2]-a[2])*t,H)
  W=np.where(closer,a[3]+(b[3]-a[3])*t,W)
  D=np.minimum(D,d)
 lines[name]=line+[points[-1]]
N=np.sin(X*.129+Y*.041)+np.cos(Y*.19-X*.078)+.48*np.sin(X*.57+Y*.33)+.26*np.cos(Y*.82-X*.49)
coast=D-W-7-3*N-4*np.sin(Y*.06)
U=np.clip((D-W+.8)/6,0,1)
Z=H+np.clip(D/6,0,1)*.14*N+U*(1.25*N+1.4*np.sin(Y*.077))
Z=Z+(np.minimum(-12,-13+N)-Z)*np.clip(coast/5,0,1)*U
# Protect the channel between capstans, including the two landings.
cut=(np.abs(X+52)<22)&(Y>124)&(Y<161)
Z=np.where(cut,np.minimum(Z,14-30*np.clip(np.minimum(Y-124,161-Y)/6,0,1)),Z)
Z=np.where((abs(X)<7)&(Y>=328)&(Y<340),.55,Z)
def ground(x,y):
 i,j=round((x+244)/2),round((y+42)/2)
 return float(Z[j,i])
# Flatten the lift seats. Offset the mesh grid away from the mechanical seam.
Z=np.where((abs(X+52)<=4)&(((Y>=108)&(Y<=124))|((Y>=162)&(Y<=178))),14,Z)
scatter=np.random.default_rng(42)
XX=X+scatter.uniform(-.51,.51,X.shape)
YY=Y+scatter.uniform(-.51,.51,Y.shape)
verts=list(zip(XX.flat,YY.flat,Z.flat));faces=[];indices=[]
colors=['moss','leaf','sand','lime','chalk','cliff','slate','stone','meadow','pearl']
for j in range(Z.shape[0]-1):
 for i in range(Z.shape[1]-1):
  k=j*Z.shape[1]+i;l=k+Z.shape[1]
  for tri in ([(k,k+1,l),(k+1,l+1,l)] if (i+j)%2 else [(k,k+1,l+1),(k,l+1,l)]):
   h=[verts[v][2] for v in tri]
   if max(h)<-9:continue
   slope=max(h)-min(h)
   dist=D[j,i];n=N[j,i]
   idx=(5 if n<0 else 6) if slope>2 else 7 if slope>1 else (3 if n>.6 else 2) if dist<2.9+.55*n else (9 if n>0 else 4) if min(h)<4 else (0 if n<-.4 else 8 if n<1 else 1)
   faces.append(tri);indices.append(idx)
# Test the terrain itself. Exclude water, jumps, props and the optional lift.
import heapq
graph={}
for a,b,c in faces:
 for i,j in ((a,b),(b,c),(c,a)):
  p,q=verts[i],verts[j]
  if min(p[2],q[2])<-.6 or abs(p[2]-q[2])>.65*math.dist(p[:2],q[:2]):continue
  graph.setdefault(i,{})[j]=graph.setdefault(j,{})[i]=math.dist(p,q)
def nearest(pt):return min(graph,key=lambda k:math.dist(verts[k],pt))
def solve(start,finish):
 src=nearest(start);dest=nearest(finish)
 dist={src:0};queue=[(0,src)];back={}
 while queue:
  d,i=heapq.heappop(queue)
  if i==dest:break
  if d>dist[i]:continue
  for j,cost in graph[i].items():
   if d+cost<dist.get(j,1e9):
    dist[j]=d+cost;back[j]=i;heapq.heappush(queue,(d+cost,j))
 trace=[dest]
 while trace[-1]!=src:trace.append(back[trace[-1]])
 return dict(metres=round(dist[dest],2),path=[verts[k] for k in reversed(trace)])
results={k:solve(points[0][:3],points[-1][:3]) for k,points in routes.items() if k!='east'}
results['direct']=solve(routes['landing'][0][:3],routes['headland'][-1][:3])
results['eastViaRack']=solve((87,124,29),(-52,175,14))
print('TRAVEL',{k:v['metres'] for k,v in results.items()})
(root/'traversal.json').write_text(json.dumps(results))
mesh=bpy.data.meshes.new('Coast');mesh.from_pydata(verts,[],faces)
for c in colors:mesh.materials.append(mats[c])
mesh.polygons.foreach_set('material_index',indices)
# A continuous colour field blends salt, ochre paths and wind-scoured grass.
layer=mesh.color_attributes.new(name='Ground',type='FLOAT_COLOR',domain='POINT')
slope=np.hypot(*np.gradient(Z))/2
def mix(a,b,t):
 t=np.clip(t,0,1)[...,None]
 return (1-t)*a+t*b
def rgb(n):return np.array(mats[n].diffuse_color)
field=mix(rgb('moss'),rgb('leaf'),.46+.22*N)
field=mix(field,rgb('chalk'),(6-Z)/4)
field=mix(field,mix(rgb('sand'),rgb('lime'),.35+.18*N),(4.3-D+N*.4)/2.4)
field=mix(field,mix(rgb('cliff'),rgb('stone'),.36+.19*N),(slope-.27)*2.3)
layer.data.foreach_set('color',field.astype('float32').ravel())
groundMat=bpy.data.materials.new('Cliff and meadow');groundMat.use_nodes=True
nodes=groundMat.node_tree.nodes
vc=nodes.new('ShaderNodeVertexColor');vc.layer_name='Ground'
groundMat.node_tree.links.new(vc.outputs['Color'],nodes.get('Principled BSDF').inputs['Base Color'])
mesh.materials.clear();mesh.materials.append(groundMat)
terrain=bpy.data.objects.new('Coast',mesh);demo.objects.link(terrain)
begin()
for j in range(5):
 h=rng.uniform(.7,1.3);x=rng.uniform(-.38,.38)
 ball((x,0,h*.32),(.44,.41,h*.6),rng.choice(['stone','chalk','slate']),1)
end('Crag')
begin()
pole(0,0,0,2.9,.21,'bark',.12)
for i in range(6):
 a=i*tau/6;x=cos(a)*1.1;y=sin(a)*1.1
 rod((0,0,1.4),(x,y,3),.13,'wood',.07)
 ball((x,y,3.1),(1.48,1.34,.92),rng.choice(['moss','leaf','meadow','moss']),2)
ball((0,0,3.89),(1.6,1.45,1.02),'leaf',2)
end('Olive')
begin()
for j in range(18):
 a=j*2.4;x=cos(a)*.64;y=sin(a)*.61
 rod((x,y,0),(x+.21,y,.34),.035,'leaf',.019)
 ball((x+.21,y,.36),(.13,.11,.17),rng.choice(['bud','bloom','pearl']))
end('Bloom')
begin()
box((0,0,-.14),(6,65,.28),'wood')
for j in range(65):
 box((0,j-32,.026),(6,.97,.05),'oak')
for x in [-2.88,2.88]:
 for y in range(-32,33,4):pole(x,y,0,1.05,.11,'brass')
 rod((x,-32,.91),(x,32,.91),.09,'wood')
end('Lift')
placements=[]
def place(n,x,y,h=None,a=0,size=1):
 if h is None:h=ground(x,y)
 o=bpy.data.objects.new(n,items[n].data);demo.objects.link(o);o.location=(x,y,h);o.rotation_euler.z=a;o.scale=(size,)*3
 placements.append([n,round(x,2),round(h,2),round(y,2),round(-math.degrees(a),2),round(size,3)])
 return o
for name,line in lines.items():
 for i in range(3,len(line)-2,2):
  x,y,h,w=line[i];dx=line[i+1][0]-x;dy=line[i+1][1]-y
  for sign in [-1,1]:
   t=sign*rng.uniform(4,w+6);u=x+dy*t;v=y-dx*t
   if ground(u,v)<-6 or abs(ground(u,v)-h)>3:continue
   n=rng.choice(['Bloom','Rush','Rush','Crag','Olive' if abs(t)>7 else 'Bloom'])
   place(n,u,v,ground(u,v)-.16,rng.random()*tau,rng.uniform(.67,1.53))
for j in range(600):
 x=rng.uniform(-216,136);y=rng.uniform(-21,354)
 if -8<ground(x,y)<-1:place('Crag',x,y,ground(x,y)-2,rng.random()*tau,rng.uniform(2,6))
for x,y in [(28,67),(87,124),(84,190),(-156,157),(-98,213),(19,244),(94,265)]:
 for i in range(3):place('Rack',x-8,y+4*i-4)
 place('Hoist',x+8,y)
 place('Arch',x,y+7,None,0,1.42)
for x,y in [(-52,110),(-52,175)]:
 for sgn in (-1,1):place('Hoist',x+sgn*5,y,14,pi if sgn==1 else 0,1.68)
place('Capstan',-48,175,14)
for i in range(10):place('Arch',-145+i*7,148,-6,0,1.7)
for i in range(8):place('Arch',105,145+i*12,-6,pi/2,2.9)
for h in [0,6,12]:
 for i in range(4):place('Arch',85+i*5,199,32+h,0,1.25)
place('Spill',-150,145,1,0,2)
place('Arch',0,332,.55,0,1.8)
begin();box((0,170,-8.21),(640,620,.4),'ocean');end('Sea')
place('Sea',0,0,0)
kit.hide_render=kit.hide_viewport=True
export(list(demo.objects),root/'Landscape.fbx')
kit.hide_viewport=False
bpy.context.view_layer.update()
export([items['Lift']],root/'FBX/Lift.fbx')
kit.hide_viewport=True
lift=place('Lift',-52,142.5,-11)
for f,h in [(1,-11),(18,-11),(140,14.06),(148,14)]:
 lift.location.z=h;lift.keyframe_insert('location',frame=f)
sc.frame_end=148;sc.render.fps=30
(root/'paths.json').write_text(json.dumps(dict(routes=routes,instances=placements)))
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
 guard.location=((-53,109,14.05),(-50,110,14.05))[i]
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
sc.cycles.samples=2
sc.render.resolution_percentage=80
for name,pos,aim,f in [('Coast',(-30,-98,370),(-30,166,0),1),('Junction',(-51,92,25),(-52,111,14),1),('SaltRacks',(87,108,40),(87,125,29),1),('Basin',(-158,138,13),(-156,158,1),1),('Crossing',(-115,139,55),(-52,142,10),148)]:
 sc.frame_set(f)
 cam=bpy.data.objects.new(name,bpy.data.cameras.new(name));studio.objects.link(cam)
 cam.location=pos;cam.data.lens=26 if name!='Coast' else 23;cam.rotation_euler=(V(aim)-V(pos)).to_track_quat('-Z','Y').to_euler()
 sc.camera=cam;sc.render.filepath=str(root/(name+'.png'))
 bpy.ops.render.render(write_still=True)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Landscape.blend'),compress=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(root/'Landscape.fbx'))
assert len(bpy.context.selected_objects)==len(placements)
assert len(next(o for o in bpy.context.selected_objects if o.name=='Coast').data.polygons)==len(faces)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(root/'FBX/Lift.fbx'))
assert len(bpy.context.selected_objects)==1
assert len(bpy.context.selected_objects[0].data.polygons)==spec['Lift']['triangles']
print('PASS',len(placements),len(faces))
