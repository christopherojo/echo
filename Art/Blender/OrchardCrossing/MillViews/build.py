"""Read-only study of the MillCourt assembly and its exported kit."""
import bpy,json,math
from mathutils import Vector
from pathlib import Path
d=Path(__file__).resolve().parent
src=d.parents[1]/'Claude/MillCourt'
out=d.parents[3]/'docs/gameplay/opening/mill-views'
out.mkdir(exist_ok=True,parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
names=['MC_Court','MC_Path','MC_Plants','MC_Water','MC_Wheel','MC_GatePost']
sizes={}
for n in names:
    bpy.ops.import_scene.fbx(filepath=str(src/'FBX'/(n+'.fbx')))
    o,=bpy.context.selected_objects
    sizes[n]=[o.dimensions.x,o.dimensions.z,o.dimensions.y]
bpy.ops.wm.open_mainfile(filepath=str(src/'MillCourt.blend'))
s=bpy.context.scene
for n in names:
    o=bpy.data.objects[n]
    print(n,o.dimensions[:],sizes[n],o.data.color_attributes.keys(),flush=True)
    assert max(abs(a-b) for a,b in zip(o.dimensions,sizes[n]))<.003
post=bpy.data.objects['MC_GatePost']
offset=math.sqrt(9.1**2-4)+.1
for i,(x,y) in enumerate([(2.3,-offset),(-2.3,-offset),(2.3,offset),(-2.3,offset)]):
    item=post if not i else post.copy()
    if i:s.collection.objects.link(item)
    item.location=(x,y,0)
bpy.data.objects['MC_LowWall'].hide_render=True
for o in s.objects:
    if o.type!='MESH':continue
    for m in o.data.materials:
        if not m or m.use_nodes:continue
        m.use_nodes=True
        nodes=m.node_tree.nodes
        diff=nodes.get('Principled BSDF')
        if o.name=='MC_Water':
            diff.inputs[0].default_value=(.06,.38,.42,1)
        elif len(o.data.color_attributes):
            col=nodes.new('ShaderNodeVertexColor');col.layer_name=o.data.color_attributes[0].name
            m.node_tree.links.new(col.outputs[0],diff.inputs[0])
s.world=bpy.data.worlds.new('Parchment');s.world.color=(.38,.32,.48)
bpy.ops.object.light_add(type='SUN',rotation=(.5,-.4,-.6));bpy.context.object.data.energy=3.2
bpy.ops.object.camera_add();cam=bpy.context.object;s.camera=cam
s.render.engine='BLENDER_EEVEE_NEXT';s.eevee.taa_render_samples=5
s.render.resolution_percentage=100;s.render.resolution_x=1200
def draw(name,eye,target,height):
    s.render.resolution_y=height
    cam.location=eye
    cam.rotation_euler=(Vector(target)-Vector(eye)).to_track_quat('-Z','Y').to_euler()
    s.render.filepath=str(out/(name+'.png'));bpy.ops.render.render(write_still=True)
cam.data.lens=22
draw('south',(0,-8.5,5.4),(0,3,.3),675)
cam.data.type='ORTHO';cam.data.ortho_scale=30
cam.rotation_euler=(0,0,math.pi);cam.location=(0,0,42)
s.render.resolution_y=1200;s.render.filepath=str(out/'plan.png');bpy.ops.render.render(write_still=True)
for o in s.objects:
    if o.name.startswith(('MC_Blossom','MC_Meadow','MC_Path')):o.hide_render=True
# Hide the outer hillside for the two elevations only.
import bmesh
court=bpy.data.objects['MC_Court']
bm=bmesh.new();bm.from_mesh(court.data)
bmesh.ops.delete(bm,geom=[v for v in bm.verts if v.co.xy.length>13.5],context='VERTS')
bm.to_mesh(court.data);bm.free()
for name,x in [('east',-45),('west',45)]:
    draw(name,(x,0,1.5),(0,0,1.5),360)
def height(n):
    o=bpy.data.objects[n]
    return round(max((o.matrix_world@v.co).z for v in o.data.vertices),3)
report={n:height(n) for n in names}
print(report,flush=True)
(out/'heights.json').write_text(json.dumps(report,indent=2))
