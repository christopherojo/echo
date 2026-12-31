"""Scale study only. Local Blender X/Y correspond to Unity X/Z in metres."""
from pathlib import Path
import bpy,math,json,random
from mathutils import Vector
d=Path(__file__).resolve().parent
out=d.parents[3]/'docs/gameplay/opening/orchard-views'
out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
s=bpy.context.scene
seed=random.Random(35)
def material(name,rgb):
    m=bpy.data.materials.new(name);m.diffuse_color=(*rgb,1);return m
stone=material('Limestone',(.45,.39,.35))
wall=material('Retaining wall',(.26,.23,.24))
water=material('Water',(.04,.35,.42))
moss=material('Bank',(.225,.285,.13))
gold=material('Gate posts',(.68,.43,.15))
def block(name,x,X,y,Y,h,m,base=-2.6,dh=0):
    mesh=bpy.data.meshes.new(name)
    v=[(a,b,z) for z in (base,h) for a,b in [(x,y),(X,y),(X,Y),(x,Y)]]
    for i in (6,7):v[i]=(*v[i][:2],h+dh)
    mesh.from_pydata(v,[],[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)])
    o=bpy.data.objects.new(name,mesh);s.collection.objects.link(o);mesh.materials.append(m)
    edge=o.modifiers.new('Light catch','BEVEL');edge.width=.028;edge.segments=1
    return o
src=d.parents[1]/'Claude/MillCourt'
with bpy.data.libraries.load(str(src/'MillCourt.blend')) as (lib,assets):
    assets.objects=['MC_Path','MC_Blossom','MC_Wheel']
path,tree,wheel=assets.objects
for o in assets.objects:
    s.collection.objects.link(o)
    for m in o.data.materials:
        if m.use_nodes:continue
        m.use_nodes=True
        c=m.node_tree.nodes.new('ShaderNodeVertexColor');c.layer_name='Shade'
        m.node_tree.links.new(c.outputs[0],m.node_tree.nodes['Principled BSDF'].inputs[0])
path.location=(13,208,0);path.rotation_euler.z=math.pi
wheel.location=(3.8,174,.14);wheel.rotation_euler.z=0;wheel.scale=(.66,)*3
end=208-math.sqrt(9.1**2-4)
walk=[]
def lane(n,x,X,z,Z,h,H):
    walk.append(dict(name=n,x=[x,X],z=[z,Z],height=[h,H]))
    block(n,x,X,z,Z,h,stone if n!='Live' else wall,dh=H-h)
for x,X,z,Z in [(9,17,152,162),(5,21,162,182),(11,15,182,end)]:
    lane('Live',x,X,z,Z,-.03,-.03)
    walk[-1]['height']=[0,0]
for n,x,X,h in [('West',7,11,1.2),('East',15,19,-.6)]:
    for z,Z,a,b in [(184,188,0,h),(188,193,h,h),(193,197,h,0)]:
        lane(n,x,X,z,Z,a,b)
    # Flush bridge to the centre at either end. No step off a terrace side.
    for z in [182,197]:
        lane(n+' landing',x,X,z,z+2,0,0)
    for x0 in (x,X-.14):
        for z,Z,a,b in [(184,188,0,h),(188,193,h,h),(193,197,h,0)]:
            if n=='East' and x0==x:a=max(0,a);b=max(0,b)
            block('Rail',x0,x0+.14,z,Z,a+.48,wall,dh=b-a)
    for i in range(1,8):
        for z,a,b in [(184,0,h),(193,h,0)]:
            y=z+i*.5
            level=a+(b-a)*i/8
            block('Riser line',x+.15,X-.15,y,y+.035,level+.018,wall,base=level-.03)
for x,X in [(1,4.98),(21.02,25)]:block('Race',x,X,162,182,-1.08,water)
for x,X in [(1,7),(19,25)]:block('Race',x,X,182,199,-1.08,water)
for x in (0,26):
    block('Outer bank',x-1.5,x+1.5,152,199,.3,moss)
for x,X in [(2,9),(17,24)]:block('Approach bank',x,X,152,162,.22,moss)
for i,(x,y) in enumerate([(5,156),(21,158),(0,166),(26,169),(0,178),(26,180),(1,191),(24,193)]):
    o=tree if not i else tree.copy()
    if i:s.collection.objects.link(o)
    o.location=(x,y,.18);o.scale=(.85,)*3;o.rotation_euler.z=i
for x in [5,20.7]:
    for i in range(10):
        y=162+2*i
        block('Coping',x,x+.3,y,y+1.97,seed.uniform(.38,.68),wall)
for y,r in [(162,4),(182,2),(end,2)]:
    for sign in [-1,1]:
        x=13+sign*(r+.3)
        block('Pier',x-.28,x+.28,y-.28,y+.28,1.35,wall)
        block('Cap',x-.32,x+.32,y-.32,y+.32,1.45,gold,1.35)
(out/'lanes.json').write_text(json.dumps(walk,indent=2))
s.world=bpy.data.worlds.new('Sky');s.world.color=(.34,.29,.45)
bpy.ops.object.light_add(type='SUN',rotation=(.52,-.54,-.7));bpy.context.object.data.energy=3.2
bpy.ops.object.camera_add();cam=bpy.context.object;s.camera=cam
s.render.engine='BLENDER_EEVEE_NEXT';s.eevee.taa_render_samples=4;s.render.resolution_percentage=100
def shot(name,w,h,eye,target,width):
    cam.location=eye
    cam.rotation_euler=(Vector(target)-Vector(eye)).to_track_quat('-Z','Y').to_euler()
    if width:
        cam.data.type='ORTHO';cam.data.ortho_scale=width
    else:cam.data.type='PERSP';cam.data.lens=21
    s.render.resolution_x=w;s.render.resolution_y=h
    s.render.filepath=str(out/(name+'.png'));bpy.ops.render.render(write_still=True)
shot('south',1280,720,(13,199,6.9),(13,186,.2),0)
shot('court',1280,720,(13,181.9,6.4),(13,170,.5),0)
shot('plan',900,1500,(13,175.5,70),(13,175.5,0),50)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(d/'Study.blend'),compress=True)
for o in s.objects:
    if o.name.startswith(('MC_Blossom','Outer bank','Approach bank')):o.hide_render=True
for n,x in [('east',60),('west',-40)]:shot(n,1500,270,(x,175.5,1.5),(13,175.5,1.5),50)
