from pathlib import Path
import math, bpy, json
from math import sin, cos, pi
from mathutils import Vector as V
from bpy_extras.object_utils import world_to_camera_view

out = Path(__file__).resolve().parent
g = out.parent
report = {}
palette = dict(iron='443850', root='412d45', bark='633d34', wood='955639', cut='e9ad67',
               brass='efb554', sap='ffe595', leaf='a1ab52', green='597652', violet='dc97fd',
               moss='718455', trail='ba8763', steel='71989e')

def reset(end, y, width):
    global s, mats
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    s = bpy.context.scene
    s.frame_end = end
    s.render.fps = 30
    s.render.resolution_x, s.render.resolution_y = 1920,1080
    mats = {}
    for name, h in palette.items():
        mat = bpy.data.materials.new(name)
        mat.diffuse_color = (*[(c/255)**2.2 for c in bytes.fromhex(h)],1)
        mats[name] = mat
    bpy.ops.object.camera_add(location=(1,y-24,24))
    c = s.camera = bpy.context.object
    c.rotation_euler = (V((0,y,1))-c.location).to_track_quat('-Z','Y').to_euler()
    c.data.type, c.data.ortho_scale = 'ORTHO', width
    for area in bpy.context.screen.areas:
        if area.type == 'VIEW_3D':
            a = area.spaces.active
            a.region_3d.view_perspective = 'CAMERA'
            a.overlay.show_overlays = False
            a.shading.type, a.shading.color_type = 'SOLID','MATERIAL'
            a.shading.show_cavity = True

def group(n, p=(0,0,0), parent=None):
    o = bpy.data.objects.new(n,None)
    s.collection.objects.link(o)
    o.parent, o.location = parent,p
    return o

def piece(n,p,size,m,parent=None,round=False):
    if round:
        bpy.ops.mesh.primitive_cylinder_add(vertices=12,radius=.5,depth=1)
    else:
        bpy.ops.mesh.primitive_cube_add(size=1)
    o = bpy.context.object
    o.name, o.parent, o.location, o.scale = n,parent,p,size
    o.data.materials.append(mats[m])
    return o

def rod(n,a,b,r,m,parent=None):
    a,b = V(a),V(b)
    o = piece(n,(a+b)/2,(2*r,2*r,(a-b).length),m,parent,True)
    o.rotation_euler = (b-a).to_track_quat('Z','Y').to_euler()
    return o

def log(parent, length, r):
    h = length/2
    for a,b,w,m in [(-h,h,r,'bark'),(-h-.02,h+.02,r*.85,'cut'),(-h-.03,h+.03,r*.54,'wood'),
                    (-h-.04,h+.04,r*.45,'cut'),(-h-.05,h+.05,r*.18,'wood')]:
        rod('Heartwood',(a,0,0),(b,0,0),w,m,parent)
    for side in (-1,1):
        x = side*h*.7
        for w,d,m in [(1.05,.15,'iron'),(1.07,.06,'brass')]:
            rod('Binding',(x-d,0,0),(x+d,0,0),w*r,m,parent)

def key(o, f, p=None, z=None, size=None):
    for prop,val in [('location',p),('rotation_euler',(0,0,z) if z is not None else None),
                     ('scale',(size,)*3 if size is not None else None)]:
        if val is not None:
            setattr(o,prop,val)
            o.keyframe_insert(prop,frame=f)

def marks(events):
    for f,n in events.items():
        s.timeline_markers.new(n,frame=f)

def actor(path, names, seq):
    with bpy.data.libraries.load(str(path)) as (src,dst):
        dst.objects = names
        dst.actions = src.actions
    for obj in dst.objects:
        s.collection.objects.link(obj)
    rig = dst.objects[0]
    rig.animation_data_clear()
    track = rig.animation_data_create().nla_tracks.new()
    for f,n,reps in seq:
        st = track.strips.new(n,f,bpy.data.actions[n])
        st.repeat = reps
    rig.rotation_mode = 'XYZ'
    return rig

def save(n, focus, check, first):
    for o in s.objects:
        if o.animation_data and o.animation_data.action:
            for c in o.animation_data.action.fcurves:
                for k in c.keyframe_points:
                    k.interpolation = 'LINEAR'
    s.frame_set(first)
    bpy.ops.wm.save_as_mainfile(filepath=str(out/(n+'.blend')),compress=True)
    bpy.ops.wm.open_mainfile(filepath=str(out/(n+'.blend')))
    scene = bpy.context.scene
    scene.frame_set(1)
    graph = bpy.context.evaluated_depsgraph_get()
    metrics = {}
    margin = 1
    for f in range(1,scene.frame_end+1):
        scene.frame_set(f)
        check(f,bpy.data.objects,metrics)
        for name in focus:
            o = bpy.data.objects[name].evaluated_get(graph)
            for p in o.bound_box:
                v = world_to_camera_view(scene,scene.camera,o.matrix_world@V(p))
                margin = min(margin,v.x,v.y,1-v.x,1-v.y)
    print(n,margin,metrics,flush=True)
    assert margin > .015
    report[n] = dict(samples=scene.frame_end,focus=focus,min_screen_margin=round(margin,4),
                     markers={m.name:m.frame for m in scene.timeline_markers},**metrics)

def ground(x,y):
    piece('Moss',(0,0,-.2),(x,y,.38),'green')
    piece('Sawdust',(0,0,-.06),(x*.66,y,.1),'trail')
    for i in range(18):
        a = i*pi/9
        piece('Fern',(x*.44*cos(a),y*.44*sin(a),.01),(1.2,.7,.06),'moss',round=True)

reset(192,0,21)
ground(16,16)
cutter = actor(g/'Cutter/Cutter.blend',['CutterRig','Cutter'],
              [(1,'Hone',2),(79,'Fell',1),(137,'Hone',2)])
cutter.location = (2,2,0)
growth = actor(g.parent/'OrchardCrossing/Growth/GrowthRise.blend',['Armature','SpitterBody'],
               [(1,'GrowthRise',1),(39,'Aim',1),(60,'Move',1),(72,'Stagger_Heavy',1),(88,'Idle',3)])
for f,x in [(1,-3),(60,-3),(72,.1),(78,-.2),(192,-.2)]:
    key(growth,f,(x,-.8,0),pi/2)
rod('Saw stump',(.9,-.8,0),(.9,-.8,.8),.54,'bark')
rod('Sapwood',(.9,-.8,.8),(.9,-.8,.83),.48,'cut')
for j in range(3):
    for i in range(14):
        def coil(k):
            a = k*pi/7
            return (.9+.56*cos(a),-.8+.56*sin(a),.23+j*.17+.025*sin(3*a))
        rod('Coil',coil(i),coil(i+1),.065,'root')
for j in range(12):
    seg = group('Tether %02d'%j)
    rod('Vine',(0,0,0),(1.04,0,0),.079,'root',seg)
    rod('Sap',(0,0,.07),(.77,0,.07),.034,'violet',seg)
    for f,x,h in [(1,-3,.06),(38,-3,.06),(52,-3,.38),(60,-3,.38),(72,.1,.19),(78,-.2,.055)]:
        length = (.54-x)/12
        key(seg,f,(x+length*j,-.8,h))
        seg.scale = (length,1,1)
        seg.keyframe_insert('scale',frame=f)
marks({1:'Rise',39:'Tighten',60:'Pull',72:'Stump',79:'Lift axe',106:'Fell',115:'Safe return'})
def lane(f,o,m):
    assert o['CutterRig'].location.x == 2 and o['Armature'].location.x >= -3.001
    assert abs(o['Tether 00'].location.x-o['Armature'].location.x)<.001
    if f == 72:
        assert abs(o['Armature'].location.x-.1)<.001
        m['pull_m'] = 3.1
save('LastCut',['Cutter','SpitterBody'],lane,49)

reset(276,0,29)
ground(22,20)
pivot = group('Capstan',(-4,2,0))
rod('Spindle',(-4,2,0),(-4,2,3.1),.45,'wood')
for z,r,m in [(.25,1.2,'iron'),(1.3,.86,'wood'),(2,.99,'brass'),(2.25,.96,'iron')]:
    rod('Drum',(0,0,z-.17),(0,0,z+.17),r,m,pivot)
for i in range(12):
    a = i*pi/6
    tooth = piece('Ratchet',(cos(a),sin(a),2.25),(.44,.25,.28),'brass',pivot)
    tooth.rotation_euler.z = a
sweep = group('Sweep',(4.5,0,.48),pivot)
log(sweep,6.7,.35)
rod('Yoke',(0,0,.47),(2,0,.47),.16,'steel',pivot)
rod('Brace',(0,0,2),(2.7,0,.61),.09,'iron',pivot)
for f,angle in [(1,0),(22,.38),(42,.38),(75,-1.57),(83,-1.71),(91,-1.57),(230,-1.57),(276,0)]:
    key(pivot,f,z=angle)
for side in (-1,1):
    x = 3+side*3.6
    rod('Gantry',(x,5,0),(x,5,5.6),.33,'wood')
    rod('Foot',(x,5,0),(x,5,.66),.5,'iron')
    rod('Knee',(x,5,3.6),(x-side*1.25,5,5.35),.19,'bark')
    rod('Rail',(x,5,5.4),(x,-2.6,5.4),.16,'steel')
rod('Lintel',(-1,5,5.5),(7,5,5.5),.33,'wood')
load = group('Bundle')
for i,(y,z) in enumerate([(-.38,0),(.38,0),(0,.63)]):
    log(group('Cargo',(0,y,z),load),5.8,.36)
cables = []
for x in (1,5):
    cables.append(rod('Hoist',(x,5,0),(x,5,1),.047,'iron'))
    rod('Hook',(x-3,0,.3),(x-3,0,1.1),.1,'brass',load)
shadow = piece('Bundle shade',(3,5,.025),(6,1.55,.024),'root')
for f,y,z in [(1,5,1),(90,5,1),(120,5,3.8),(148,-2,3.8),(165,-2,3.8),(171,-2,2.95),
              (177,-2,.39),(181,-2,.64),(185,-2,.39),(223,-2,.39),(244,-2,3.8),(270,5,3.8),(276,5,1)]:
    key(load,f,(3,y,z))
    key(shadow,f,(3,y,.025))
    for i,c in enumerate(cables):
        key(c,f,(1+i*4,y,(5.4+z+.98)/2))
        c.scale.z = 5.4-z-.98
        c.keyframe_insert('scale',frame=f)
brake = group('Pawl',(-5.2,2,2.25))
rod('Handle',(-.15,0,0),(-2,0,0),.14,'iron',brake)
rod('Grip',(-1.4,0,0),(-2,0,0),.23,'sap',brake)
for f,a in [(1,-1.3),(78,-1.3),(90,0),(113,0),(120,-1.3),(177,-1.3),(186,0),(222,0),(230,-1.3)]:
    key(brake,f,z=a)
marks({1:'Wind',42:'Sweep starts',75:'Stop',90:'Brake open',120:'Traverse',148:'Lock drop',
       165:'Release',177:'Slam',186:'Brake exposed',223:'Lift clear',230:'Unwind'})
def machine(f,o,m):
    c = o['Sweep'].matrix_world.translation
    b = o['Bundle'].location
    assert abs(c.x)+3.55 < 11 and abs(c.y)+3.55 < 10
    assert abs(b.y-o['Bundle shade'].location.y)<.001 and b.z>=.389
    if f==177:
        assert (b-V((3,-2,.39))).length<.001
        m['impact_xyz'] = [3,-2,.39]
    if f in [1,276]:
        assert abs(o['Capstan'].rotation_euler.z)<.001 and abs(b.y-5)<.001
save('Brake',['Heartwood','Heartwood.010','Grip','Drum'],machine,148)

def court():
    reset(134,17,25)
    with bpy.data.libraries.load(str(g/'Stag/Encounter.blend')) as (src,dst):
        dst.objects = [n for n in src.objects if n in ['Catch','Catch.001'] or n.startswith('RH_')]
    for obj in dst.objects:
        s.collection.objects.link(obj)
    s.frame_set(100)
    for o in dst.objects:
        if o.animation_data:
            loc, rot, scale = o.location.copy(),o.rotation_euler.copy(),o.scale.copy()
            o.animation_data_clear()
            o.location,o.rotation_euler,o.scale = loc,rot,scale

def tine(r):
    return r.matrix_world @ r.pose.bones['Rack1'].matrix @ V((.57,-.64,.61))

court()
stag = actor(g/'Stag/BelfryStag.blend',['StagRig','BelfryStag'],
             [(1,'Scrape',1),(36,'Charge',2),(72,'Snag',1)])
direction = V((.44,-math.sqrt(1-.44**2),0))
lateral = V((-direction.y,direction.x,0))
target = V((4,13,0))-direction*2.5634-lateral*.57
angle = math.asin(.44)
for f in range(1,135):
    key(stag,f,target-direction*5.76*min(1,max(0,(72-f)/36)),angle)
bough = group('Hooked limb')
rod('Limb',(-4,0,0),(0,0,0),.18,'bark',bough)
for x in [-3.8,-2.8,-2.1,-.45]:
    rod('Fork',(x,0,0),(x-.28,.35,.52),.09,'wood',bough)
    rod('Bud',(x-.28,.35,.52),(x-.44,.46,.62),.13,'leaf',bough)
for x in [-1.4,-1.1]:
    rod('Split',(x,0,0),(x+.09,0,0),.2,'cut',bough)
for f in range(1,73):
    s.frame_set(f)
    if f >= 36:
        tip = tine(stag)
        key(bough,f,tip,angle)
        bough.rotation_euler.y = math.asin((.27-tip.z)/4)
        bough.keyframe_insert('rotation_euler',frame=f)
for f in (73,84,111,122):
    t = min(1,(f-72)/12)
    key(bough,f,tip.lerp(V((3.2,12.8,.21)),t),angle*(1-t),int(f<122))
    bough.rotation_euler.y = math.asin((.27-tip.z)/4)*(1-t)
    bough.keyframe_insert('rotation_euler',frame=f)
marks({1:'Reach',20:'Lock',36:'Hook',72:'Cancel at band',84:'Limb down',113:'Leave snag'})
def drag(f,o,m):
    p = tine(o['StagRig'])
    if 36<=f<=72:
        assert (o['Hooked limb'].location-p).length<.002
        foot = o['Hooked limb'].matrix_world@V((-4,0,0))
        assert abs(foot.z-.27)<.002
    if f==72:
        err = math.hypot(p.x-4,p.y-13)
        m['tine_to_post_axis_m'] = round(err,5)
        assert err<.04, p
save('Hook',['BelfryStag','Limb'],drag,45)

court()
stag = actor(g/'Stag/BelfryStag.blend',['StagRig','BelfryStag'],
             [(1,'Scrape',1),(36,'Charge',2),(72,'Brake',1),(98,'Listen',1)])
flight = stag.animation_data.nla_tracks[0].strips[1]
flight.repeat = 1
flight.scale = 2
rod('Stump',(0,17,0),(0,17,.79),.68,'bark')
rod('Crosscut',(0,17,.79),(0,17,.83),.62,'cut')
rod('Ring',(0,17,.83),(0,17,.84),.43,'wood')
rod('Ring',(0,17,.84),(0,17,.85),.35,'cut')
for f in range(1,135):
    u = min(1,max(0,(f-36)/36))
    key(stag,f,(0,20.6-u*7.2,1.7658*4*u*(1-u)),0)
    stag.rotation_euler.x = -.23*sin(2*pi*u)
    stag.keyframe_insert('rotation_euler',frame=f)
marks({1:'Gather',20:'Commit',36:'Vault',54:'Clear stump',72:'Land',73:'Flank open',98:'Listen'})
def vault(f,o,m):
    pos = o['StagRig'].location
    assert 12.79<=pos.y<=20.61 and abs(pos.x)<.001
    if 36<=f<=72:
        mesh = o['BelfryStag'].evaluated_get(bpy.context.evaluated_depsgraph_get())
        for v in mesh.data.vertices:
            p = mesh.matrix_world@v.co
            if p.x**2+(p.y-17)**2 <= .68**2:
                m['lowest_vertex_over_stump_m'] = min(m.get('lowest_vertex_over_stump_m',10),round(p.z-.85,4))
                assert p.z>.85, (f,p)
    if f==72:
        assert pos.z<.001
save('Vault',['BelfryStag','Stump'],vault,54)
(out/'verified.json').write_text(json.dumps(report,indent=2)+'\n')

