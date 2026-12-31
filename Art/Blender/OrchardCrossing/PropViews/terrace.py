"""Three standalone Orchard modules, 1 Blender unit per metre."""
import bpy,bmesh,math,json,random
from pathlib import Path
from mathutils import Vector as V,Matrix
from math import sin,cos,pi
d=Path(__file__).resolve().parent
out=d.parents[3]/'docs/gameplay/opening/prop-views'
out.mkdir(exist_ok=True,parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
s=bpy.context.scene
pal=json.loads((d.parent/'modules.json').read_text())['colors_sRGB']
mats={}
for n,h in pal.items():
    m=mats[n]=bpy.data.materials.new('OC_'+n)
    m.diffuse_color=tuple((v/12.92 if v<.04045 else ((v+.055)/1.055)**2.4) for v in (x/255 for x in bytes.fromhex(h)))+(1,)
r=random.Random(36);objects=[];report={}
def start():
    global bm,slots
    bm=bmesh.new();slots=[]
def part(result,n):
    if n not in slots:slots.append(n)
    for v in result['verts']:
        for f in v.link_faces:f.material_index=slots.index(n)
def box(p,size,n,b=.022):
    a=bmesh.ops.create_cube(bm,size=1,matrix=Matrix.Translation(p)@Matrix.Diagonal((*size,1)))
    part(a,n)
    if b:bmesh.ops.bevel(bm,geom=list({e for v in a['verts'] for e in v.link_edges}),offset=b,segments=1,affect='EDGES')
def ball(p,size,n):
    part(bmesh.ops.create_icosphere(bm,subdivisions=1,radius=1,matrix=Matrix.Translation(p)@Matrix.Diagonal((*size,1))),n)
def rod(a,b,w,t,n):
    a,b=V(a),V(b);v=b-a
    part(bmesh.ops.create_cone(bm,segments=7,radius1=w,radius2=t,depth=v.length,cap_ends=True,
        matrix=Matrix.Translation((a+b)*.5)@v.to_track_quat('Z','Y').to_matrix().to_4x4()),n)
def bounds(o):
    return [[fn((o.matrix_world@v.co)[i] for v in o.data.vertices) for i in range(3)] for fn in (min,max)]
def finish(n):
    name='OC_'+n
    me=bpy.data.meshes.new(name)
    for key in slots:me.materials.append(mats[key])
    bm.to_mesh(me);bm.free();me.update()
    assert not me.validate()
    o=bpy.data.objects.new(name,me);s.collection.objects.link(o);objects.append(o)
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
    me.calc_loop_triangles()
    report[name]=dict(bounds=bounds(o),triangles=len(me.loop_triangles),materials=[m.name for m in me.materials])
    bpy.ops.export_scene.fbx(filepath=str(d/(name+'.fbx')),use_selection=True,object_types={'MESH'},use_triangles=True,
        axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,bake_anim=False)
start()
box((0,0,.54),(1.96,.55,1.06),'joint')
for j in range(3):
    xs=[-1,-.31,.33,1] if j!=1 else [-1,-.65,.01,.66,1]
    for a,b in zip(xs,xs[1:]):
        box(((a+b)/2,0,.18+j*.36),(b-a-.009,.61,.35),r.choice(['stone','cool','pale']))
for x in [-.5,.5]:box((x,0,1.14),(.996,.76,.12),'chalk')
for i in range(12):
    x=-.86+i*.156;y=r.uniform(-.21,.22)
    ball((x,y,1.22),(.14,.165,.097),'moss')
    for k in range(3):
        a=2*pi*k/3
        ball((x+.06*cos(a),y+.06*sin(a),1.29),(.078,.065,.105),'leaf')
    if i%3:
        for k in range(5):
            a=k*2*pi/5;ball((x+.048*cos(a),y+.048*sin(a),1.39),(.05,.049,.044),'bloom' if i%2 else 'petal')
        ball((x,y,1.42),(.028,)*3,'pear')
for x in [-.74,.32,.68]:
    rod((x,0,1.29),(x,-.415,1.22),.022,.017,'moss')
    for k in range(6):
        ball((x+.058*(-1)**k,-.407,1.2-.07*k),(.084,.036,.084),'leaf' if k%3 else 'moss')
finish('OrchardWall')
start()
for j in range(5):
    prev=None
    for i in range(21):
        u=i/20;a=4.8*u+j*1.33
        p=V(((j-2)*.192+.16*sin(a)+.25*u*u,.14*cos(a),-(1.36+.74*(j%2)+.38*(j==2))*u))
        w=(.09+.021*(j%2))*(1-.86*u)
        wire=p+V((.45*w*sin(a*2),-w,0))
        if prev:
            rod(prev,p,pw*1.02,w,'root')
            rod(lead,wire,.013,.012,'brass')
            if i in (5,12,17):rod(prev,prev.lerp(p,.36),pw+.012,pw+.009,'brass')
        prev,pw,lead=p,w,wire
    ball(p,(.033,.033,.055),'bright')
finish('BrassRoots')
start()
for sgn in [-1,1]:
    for k in range(5):
        z=(k-2)*.19
        box((sgn*.24,0,z),(.25,.51,.184),'cool' if k%2 else 'stone')
box((0,0,0),(.27,.49,.946),'ash')
for z in [-.51,.51]:
    box((0,0,z),(.81,.64,.103),'chalk')
    box((0,0,z*.84),(.758,.55,.045),'brass',.008)
for side in [-1,1]:
    for sign in [-1,1]:
        for h in [-1,1]:
            rod((0,side*.271,h*.28),(sign*.204,side*.271,0),.023,.023,'bronze')
            rod((0,side*.285,h*.23),(sign*.16,side*.285,0),.011,.011,'vein')
    ball((0,side*.263,0),(.07,.028,.108),'brass')
finish('CarvedFloat')
s.world=bpy.data.worlds.new('Soft fill');s.world.color=(.38,.34,.49)
bpy.ops.object.light_add(type='SUN',rotation=(.52,-.36,-.55));bpy.context.object.data.energy=3.3
bpy.ops.object.camera_add();cam=bpy.context.object;s.camera=cam;cam.data.type='ORTHO'
s.render.engine='BLENDER_EEVEE_NEXT';s.eevee.taa_render_samples=4;s.render.film_transparent=True
s.render.resolution_x=720;s.render.resolution_y=576;s.render.resolution_percentage=100
for o in objects:
    for other in objects:other.hide_render=other!=o
    lo,hi=map(V,bounds(o));c=(lo+hi)*.5
    cam.data.ortho_scale=max((hi-lo).x,(hi-lo).z*1.25)*1.32
    for label,v in [('front',(0,-8,0)),('side',(8,0,0)),('back',(0,8,0)),('angle',(5,-7,4))]:
        cam.location=c+V(v);cam.rotation_euler=(-V(v)).to_track_quat('-Z','Y').to_euler()
        s.render.filepath=str(out/(o.name+'-'+label+'.png'));bpy.ops.render.render(write_still=True)
for o,pos in zip(objects,[(-1.6,0,0),(.3,0,2.2),(1.85,0,1.2)]):
    o.location=pos;o.hide_render=False
cam.location=(3,-9,4);cam.rotation_euler=(V((0,0,1))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=6.1
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(d/'Terrace.blend'),compress=True)
for name,spec in report.items():
    bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(d/(name+'.fbx')))
    o,=bpy.context.selected_objects
    assert o.location.length<.001 and len(o.data.polygons)==spec['triangles']
    assert len(o.material_slots)==len(spec['materials'])
    assert max(abs(a-b) for a,b in zip(V(bounds(o)[1])-V(bounds(o)[0]),V(spec['bounds'][1])-V(spec['bounds'][0])))<.002
(d/'terrace-verified.json').write_text(json.dumps(report,indent=2))
