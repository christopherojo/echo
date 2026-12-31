"""Greenwood regional blockout. Run using Blender 4.2 --background --factory-startup -P build.py."""
from pathlib import Path
from math import pi, dist
import json, random, sys
import bpy
import numpy as np
from mathutils import Vector

out = Path(__file__).resolve().parent
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version = 0
sc = bpy.context.scene
sc.frame_end = 151
sc.render.fps = 30
rng = random.Random(430)
# East, north, elevation. Increasing north points up on the map.
mill = [(0,0,0),(0,12,0),(0,16,0),(0,24,2),(0,28,2),(0,40,2)]
lift = [mill[1],(12,12,0),(12,16,0),(12,24,2),(12,28,2),mill[4]]
lower = [mill[-1],(0,46,2),(14,50,3),(22,58,4),(30,58,4),(38,58,4),
         (52,67,6),(44,83,8),(14,79,9),(-6,87,10),(-16,100,10),(-32,100,10)]
climb = [lower[-1],(-32,114,10),(-20,124,12),(7,115,14),(31,116,15),
         (50,130,16),(60,130,16),(70,130,16),(74,149,19),(56,163,20),
         (27,157,20),(16,157,20)]
high = [climb[-1],(-16,157,20)]
west = [high[-1],(-26,157,20),(-42,170,24),(-50,170,24),(-58,170,24),
        (-69,184,26),(-58,202,28),(-35,201,28),(-20,190,28),(0,198,28),(0,207,28)]
hall = [west[-1],(0,210,28),(0,213,28),(0,221,28),(0,227,28),(0,230,28),(-12,230,28)]
fork = [lower[5],(30,67,4),(21,68,5),lower[8]]
rim = [climb[2],(-42,129,14),(-61,119,17),(-65,102,19)]
nest = [climb[9],(48,179,23),(27,190,26),(20,184,27)]
routes = dict(Mill=mill, Lower=lower, Climb=climb, Canopy=high, West=west,
              Hall=hall, Lift=lift, Brook=fork, Rim=rim, Nest=nest)
anchors = dict(Approach=mill[0], Brake=(7.44,13.60,.67), Growth=lower[4], Machine=lower[-1],
               Camp=climb[6], Cutters=west[3], RootHall=hall[1], Stag=hall[4], MillLink=hall[-1])
def collection(name):
    c=bpy.data.collections.new(name)
    sc.collection.children.link(c)
    return c

land=collection('01  River gorge')
woods=collection('02  Cedars and understory')
props=collection('03  Timber yards and canopy')
marks=collection('04  Anchors and sightlines')

def empty(name, location):
    o=bpy.data.objects.new(name,None)
    marks.objects.link(o)
    o.location=location
    return o
pins={k:empty(k,v) for k,v in anchors.items()}

def assembly(name):
    with bpy.data.libraries.load(str(out.parent/name/(name+'.blend'))) as (src,dst):
        dst.collections=[s for s in src.collections if s.startswith('01 ')]
    for c in dst.collections:
        sc.collection.children.link(c)
        c.name=name+' assembly'
        for o in list(c.objects):
            x,y,z=o.location
            if name=='RootHall':
                o.parent=pins['RootHall']
                if o.name.startswith('RH_Crown') and y<9: o.scale.x=.45
                if x<-12 and y>18: c.objects.unlink(o)
            elif o.name.startswith('GW_'):
                if o.name.startswith('GW_Cedar') and y<6: o.scale=(.31,)*3
                if y>41 or (o.name.startswith('GW_Lodge') and y>35) or (o.name.startswith('GW_Rail') and abs(x-7)<.1 and abs(y-13.92)<.1):
                    c.objects.unlink(o)
assembly('Rescue')
assembly('RootHall')
sc.frame_set(72)
templates={o.name.split('.')[0]:o for o in sc.objects if o.name.startswith('GW_')}
assert all('GW_'+n in templates for n in ('Cedar','Stump','Lodge','Logs','Wheel'))
def place(n,x,y,z,angle=0,size=1,c=props):
    o=bpy.data.objects.new(n,templates['GW_'+n].data)
    c.objects.link(o)
    o.location=(x,y,z)
    o.rotation_euler.z=angle
    o.scale=(size,)*3
    return o

def material(name,h):
    m=bpy.data.materials.new(name)
    m.diffuse_color=tuple((a/255)**2.2 for a in bytes.fromhex(h))+(1,)
    m.use_nodes=True
    m.node_tree.nodes['Principled BSDF'].inputs[0].default_value=m.diffuse_color
    return m

def surface(name,verts,faces,mats,group=land):
    data=bpy.data.meshes.new(name)
    data.from_pydata(verts,[],faces)
    for m in mats: data.materials.append(m)
    data.update()
    assert not data.validate()
    o=bpy.data.objects.new(name,data)
    group.objects.link(o)
    return o

# Distance fields carve the roads into the same mesh that forms the escarpments.
X,Y=np.meshgrid(np.arange(-100,101),np.arange(-10,251))
D=np.full(X.shape,999.,dtype=float)
H=np.zeros_like(D)
def carve(d,h):
    hit=d<D
    H[hit]=np.broadcast_to(h,X.shape)[hit]
    D[hit]=d[hit]
for road in [lower,climb,west,fork,rim,nest]:
    for (x,y,z),(a,b,c) in zip(road,road[1:]):
        t=np.clip(((X-x)*(a-x)+(Y-y)*(b-y))/((a-x)**2+(b-y)**2),0,1)
        carve(np.hypot(X-x-t*(a-x),Y-y-t*(b-y))-3.4,z+t*(c-z))
for x,y,z in [lower[4],climb[6],west[3],rim[-1],nest[-1]]:
    carve(np.hypot(X-x,Y-y)-(9 if x in (30,60,-50) else 5),z)
carve(np.maximum(abs(X+32)-13,abs(Y-100)-12),10)
for x,y,z in [(60,119,16),(60,141,16),(50,139,16)]:
    carve(np.hypot(X-x,Y-y)-5,z)
def smooth(t):
    u=np.clip(t,0,1)
    return u*u*(3-2*u)
noise=1.7*np.sin(X*.27)*np.cos(Y*.18)+.6*np.cos(X*.65+Y*.51)
basin=.11*Y-10+noise+np.sin((X+Y)*.093)*4
basin+=smooth((abs(X)-62)/38)*38
basin+=smooth((Y-228)/20)*39
basin-=12*np.exp(-((X/12)**2+((Y-157)/22)**2))
basin=np.where(Y<39,np.minimum(basin,-6),basin)
basin=np.where((Y>207)&(abs(X)<21)&(Y<236),np.minimum(basin,15),basin)
Z=H+(basin-H)*smooth(D/6)
# Leave the approach and Root Hall decks exposed right up to their open edges.
Z=np.where((Y<40)&(abs(X)<=5),np.minimum(Z,-2),Z)
Z=np.where((Y>207)&(abs(X)<=6),np.minimum(Z,16),Z)
Z=np.where((abs(X)<16) & (abs(Y-157)<4),np.minimum(Z,19.56),Z)
def sample(x,y):
    return float(Z[round(y)+10,round(x)+100])

palette=[material(n,h) for n,h in [('Fern','637244'),('Sunlit leaf','93994d'),('Peat','574045'),
         ('Ochre','c68f54'),('Clay','b97b49'),('Shale','645773'),('Basalt','49445b'),('Grass','829048')]]
slope=np.hypot(*np.gradient(Z))
C=np.where(slope>1,np.where(noise>0,5,6),np.where(noise>.5,1,0))
C=np.where(D<.2,7,C)
C=np.where(D<-.85,np.where(noise>-.65,3,4),C)
C=np.where((Z<-.5),2,C)
w=X.shape[1]
verts=list(zip(X.ravel().tolist(),Y.ravel().tolist(),Z.ravel().tolist()))
faces=[]
ids=[]
for j in range(len(Y)-1):
    for i in range(w-1):
        a=j*w+i
        faces.extend([(a,a+1,a+w+1),(a,a+w+1,a+w)])
        ids.extend([int(C[j,i]),int(C[j+1,i+1])])
ground=surface('Greenwood • connected terrain',verts,faces,palette)
ground.data.polygons.foreach_set('material_index',np.array(ids,dtype=np.int32))
water=material('Deep millrace','377c85')
surface('Flooded valley',[(-100,-10,-3),(100,-10,-3),(100,250,-3),(-100,250,-3)],[(0,1,2,3)],[water])

oak=material('Planed oak','a56342')
dark=material('Weathered bark','4a3031')
gold=material('Resin band','dfa646')
def beam(name,a,b,r,m,side=8):
    d=Vector(b)-Vector(a)
    bpy.ops.mesh.primitive_cylinder_add(vertices=side,radius=r,depth=d.length,location=(Vector(a)+Vector(b))/2)
    o=bpy.context.object
    o.name=name
    o.rotation_euler=d.to_track_quat('Z','Y').to_euler()
    o.data.materials.append(m)
    for c in list(o.users_collection): c.objects.unlink(o)
    props.objects.link(o)
    return o

# Single splayed deck with paired stringers, tree supports, lashings and rails.
surface('Canopy • single deck',[(x,y,z) for z in [19.62,20] for x,y in
        [(-16,154.5),(16,154.5),(16,159.5),(-16,159.5)]],
        [(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],[oak],props)
for y in [154.6,159.4]:
    beam('Stringer',(-16,y,19.4),(16,y,19.4),.42,dark)
    beam('Handrail',(-16,y,20.86),(16,y,20.86),.09,oak)
    for x in range(-15,16,5):
        beam('Post',(x,y,19.3),(x,y,21),.17,dark)
        beam('Lashing',(x,y,20.68),(x,y,20.81),.19,gold)
    for x in [-10,10]:
        beam('Pile',(x,y,sample(x,round(y))-1),(x,y,19.6),.77,dark)
        beam('Knee',(x,y,13),(x*.36,y,19.35),.34,oak)
for x in [-10,0,10]:
    beam('Cross tie',(x,154.6,20),(x,159.4,20),.052,gold)
for x,y,angle in [(60,119,0),(60,141,pi),(50,139,pi)]:
    place('Lodge',x,y,16,angle)
for x,y,h in [(-45,92,10),(-19.5,108,10),(58,123,16),(49,136,16),(-68,102,19),(17,185,27)]:
    place('Logs',x,y,h,pi/2,.8)
for x,y,h in [(-44,109,10),(-19.5,91,10),(-62,103,19),(57,137,16)]:
    place('Stump',x,y,h,0,.56)
for x,y,h in [(-45,100,10),(-19,100,10)]:
    beam('Winch bollard',(x,y,h-2),(x,y,h+4),.52,dark)
    for z in [h+2.9,h+3.4]:
        beam('Banded support',(x,y,z),(x,y,z+.26),.54,gold)
# Shift the east marker away from the arrival.
for ob in props.objects:
    if ob.location.x==-19 and ob.location.y==100: ob.location.y+=6
for x,y in [(-12,152),(12,162),(12,152),(-12,162)]:
    h=sample(x,y)
    place('Cedar',x,y,h,0,(21-h)/20,woods)
sites=[]
for _ in range(2600):
    x,y=rng.randrange(-92,93),rng.randrange(3,242)
    h=sample(x,y)
    if h<-3 or D[y+10,x+100]<3 or slope[y+10,x+100]>1.3: continue
    if (y<45 and abs(x)<23) or (y>197 and abs(x)<26) or (y>220 and x<0):continue
    if 149<y<166 and abs(x)<23:continue
    if any((a-x)**2+(b-y)**2<48 for a,b in sites):continue
    sites.append((x,y))
    place('Cedar',x,y,h-.45,rng.random()*6,rng.uniform(.33,.82),woods)
    if len(sites)==185: break
for _ in range(2600):
    x,y=rng.randrange(-83,84),rng.randrange(42,206)
    if .25<D[y+10,x+100]<1.7 and slope[y+10,x+100]<1 and abs(y-157)>3:
        place('Stump',x,y,sample(x,y),rng.random()*pi,rng.uniform(.14,.46),woods)
# Verify deck heights, arena bounds and grade on the actual triangle surface.
def height(x,y):
    i,j=int(np.floor(x)),int(np.floor(y))
    a,b=x-i,y-j
    return ((1-max(a,b))*sample(i,j)+min(a,b)*sample(i+1,j+1)+
            max(0,a-b)*sample(i+1,j)+max(0,b-a)*sample(i,j+1))
stats={}
for name,path in routes.items():
    length=sum(dist(a,b) for a,b in zip(path,path[1:]))
    item=dict(length=round(length,2))
    if name in ['Lower','Climb','West','Rim','Nest','Brook']:
        pts=[]
        for a,b in zip(path,path[1:]):
            pts.extend(np.linspace(a,b,int(dist(a,b)*4)+1)[:-1])
        pts.append(path[-1])
        h=[height(x,y) for x,y,z in pts]
        item['max_grade']=round(max(abs(p-q)/dist(a[:2],b[:2]) for a,b,p,q in zip(pts,pts[1:],h,h[1:])),3)
        item['surface_length']=round(sum(dist((*a[:2],p),(*b[:2],q)) for a,b,p,q in zip(pts,pts[1:],h,h[1:])),2)
    stats[name]=item
print(stats,flush=True)
assert all(sample(x,y)==10 for x in range(-43,-20) for y in range(90,111))
assert all(sample(x,y)==z for x,y,z in (lower[0],*high,west[-1]))
assert all(sample(x,40)==2 and sample(x,207)==28 for x in range(-2,3))
def unity(v): return [v[0],v[2],v[1]]
(out/'Routes.json').write_text(json.dumps(dict(units='Unity metres XYZ',anchors={n:unity(v) for n,v in anchors.items()},
    routes={n:list(map(unity,r)) for n,r in routes.items()},checks=stats),indent=2))

# Keep the machine volume free of branches as well as trunks.
def intrudes(o):
    if o.type!='MESH' or o==ground: return False
    corners=[o.matrix_world@Vector(p) for p in o.bound_box]
    return all(min(v[i] for v in corners)<b and max(v[i] for v in corners)>a
               for i,(a,b) in enumerate([(-43,-21),(90,110),(10.01,15)]))
bpy.context.view_layer.update()
for ob in woods.objects:
    if intrudes(ob): ob.scale*=.52
bpy.context.view_layer.update()
assert not [ob for ob in sc.objects if intrudes(ob)]
assert all(stats[key]['max_grade']<.45 for key in ['Lower','Climb','West','Rim','Nest','Brook'])
sc.world=bpy.data.worlds.new('Morning')
sc.world.use_nodes=True
sc.world.node_tree.nodes.get('Background').inputs[0].default_value=(.48,.62,.95,1)
sc.world.node_tree.nodes.get('Background').inputs[1].default_value=.66
sun=bpy.data.objects.new('Sun',bpy.data.lights.new('Sun','SUN'))
marks.objects.link(sun)
sun.rotation_euler=(.43,-.65,-.35)
sun.data.energy=3.8
sun.data.color=(1,.87,.68)
sun.data.angle=.14
sc.render.engine='CYCLES'
sc.cycles.samples=2
sc.cycles.max_bounces=1
sc.cycles.use_denoising=True
sc.render.resolution_x,sc.render.resolution_y=800,450
sc.render.resolution_percentage=100
sc.view_settings.exposure=.65
views=[
 ('Mill',(2,4.5,11),(5,14,1),1),
 ('Yard',(-31,82,26),(-32,100,10),72),
 ('Camp',(60,113,29),(60,131,17),72),
 ('Canopy',(15,144,32),(2,157,19),72),
 ('Hall',(0,215,37),(0,226,29),72),
 ('Rim',(-69,99,24),(-32,100,10),72)]
for name,pos,aim,frame in views:
    cam=bpy.data.objects.new(name,bpy.data.cameras.new(name))
    marks.objects.link(cam)
    cam.location=pos
    cam.rotation_euler=(Vector(aim)-Vector(pos)).to_track_quat('-Z','Y').to_euler()
    cam.data.lens=26
    sc.camera=cam
    sc.frame_set(frame)
    if '--views' in sys.argv and ('--only' not in sys.argv or name in sys.argv):
        sc.render.filepath=str(out/(name+'.png'))
        bpy.ops.render.render(write_still=True)
sc.camera=bpy.data.objects['Canopy']
sc.frame_set(72)
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            area.spaces.active.region_3d.view_perspective='CAMERA'
            area.spaces.active.overlay.show_overlays=False
file=str(out/'Greenwood.blend')
bpy.ops.wm.save_as_mainfile(filepath=file,compress=True)
bpy.ops.wm.open_mainfile(filepath=file)
assert not bpy.data.libraries
for k,v in anchors.items():
    assert dist(bpy.data.objects[k].matrix_world.translation,v)<.001
print('REOPENED',len(bpy.context.scene.objects),'objects',len(sites),'cedars')



# Scale map, north up. Elevation bands from the same vertex field as the scene.
svg=['<svg xmlns="http://www.w3.org/2000/svg" width="920" height="1180" viewBox="0 0 920 1180">',
     '<rect width="920" height="1180" fill="#142d2a"/>',
     '<g font-family="Segoe UI, sans-serif" fill="#fff4d9">',
     '<text x="55" y="54" font-size="35" font-weight="700">Greenwood</text>',
     '<text x="55" y="84" font-size="17">Timber route   /   642 m to the mill exit   /   28 m net ascent</text>',
     '<text x="815" y="71" font-size="19">N ↑</text>']
def xy(x,y): return 460+4*x,1070-4*y
colors=['#24445a','#22413b','#2b5041','#335c4c','#416d53','#517b59','#668762','#74915f']
for y in range(0,240,2):
    start=-100
    last=None
    for x in range(-100,103,2):
        c=colors[max(0,min(7,int(sample(x,y)//5)+1))] if x<=100 else None
        if c!=last:
            if last:
                a,b=xy(start,y)
                svg.append(f'<rect x="{a}" y="{b-8}" width="{4*(x-start)}" height="8" fill="{last}"/>')
            last,start=c,x
for i,(n,path) in enumerate(routes.items()):
    pts=' '.join('%s,%s'%xy(x,y) for x,y,z in path)
    ink='#ffe3a3' if i<6 else '#77f0d5'
    svg.append(f'<polyline points="{pts}" stroke="{ink}" stroke-width="5" fill="none" stroke-linejoin="round"/>')
labels=[('MillLink','Mill return',-135,6),('Stag','Stag court',14,5),('RootHall','Root Hall',14,6),
        ('Cutters','Cutters',-34,-25),('Camp','Camp',12,18),('Machine','Timber yard',-65,30),
        ('Growth','Growth',-22,34),('Brake','Rescue',21,4),('Approach','Salt road',-104,-5)]
anchors.update(Rim=rim[-1],Nest=nest[-1],Bridge=(0,157,20))
for key,txt,dx,dy in labels+[('Rim','Rim',-60,-7),('Nest','Lookout',-12,-21),('Bridge','Canopy',-41,-18)]:
    a,b=xy(*anchors[key][:2])
    svg.append(f'<circle cx="{a}" cy="{b}" r="7" fill="#fda567" stroke="#142d2a" stroke-width="3"/>')
    svg.append(f'<text x="{a+dx}" y="{b+dy}" font-size="18" font-weight="600" stroke="#142d2a" stroke-width="4" paint-order="stroke">{txt}</text>')
svg+=['<path d="M60 1120h80" stroke="#ffe3a3" stroke-width="5"/>',
      '<text x="150" y="1126" font-size="17">20 m   /   Main route</text>',
      '<path d="M390 1120h45" stroke="#77f0d5" stroke-width="5"/>',
      '<text x="450" y="1126" font-size="17">Optional</text>',
      '<text x="585" y="1126" font-size="17">Lighter greens rise uphill</text></g></svg>']
(out/'Map.svg').write_text('\n'.join(svg),encoding='utf8')

