"""Orchard assembly and orthographic handoff. Blender 4.2."""
import bpy,bmesh,json,math
from pathlib import Path
from mathutils import Vector
d=Path(__file__).resolve().parent
out=d.parents[3]/'docs/gameplay/opening/prop-views'
out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
s=bpy.context.scene
def load(src,names):
    with bpy.data.libraries.load(str(src)) as (lib,dst):
        dst.objects=names
    for o in dst.objects:
        s.collection.objects.link(o)
        o.hide_render=False;o.hide_viewport=False
    return dst.objects
cart,pears=load(d.parents[1]/'ForgottenVillage/ForgottenVillage.blend',['FV_Handcart','FV_Pears'])
sluice,=load(d.parent/'OrchardCrossing.blend',['OC_Sluice'])
sluice.location=(0,0,0)
sluice.rotation_euler=(0,0,0)
bm=bmesh.new();bm.from_mesh(cart.data)
sacks=[f for f in bm.faces if cart.data.materials[f.material_index].name.startswith('FV_pearl')]
assert sacks
bmesh.ops.delete(bm,geom=list({v for f in sacks for v in f.verts}),context='VERTS')
bm.to_mesh(cart.data);bm.free()
parts=[cart]
for i in range(4):
    o=pears.copy();s.collection.objects.link(o)
    o.location=((i%2-.5)*.61,(i//2-.5)*.66-.035,.77)
    o.rotation_euler.z=i*1.63;o.scale=(.63,)*3
    parts.append(o)
bpy.data.objects.remove(pears,do_unlink=True)
for x in [-.58,.58]:
    bpy.ops.mesh.primitive_cube_add(size=1,location=(x,-1.63,.31))
    o=bpy.context.object;o.dimensions=(.11,.12,.62)
    o.data.materials.append(bpy.data.materials['FV_oak']);parts.append(o)
bpy.context.view_layer.update()
bpy.ops.object.select_all(action='DESELECT')
for o in parts:o.select_set(True)
bpy.context.view_layer.objects.active=cart;bpy.ops.object.join()
cart.name='OC_PearCart'
bpy.ops.object.material_slot_remove_unused()
file=d/'OC_PearCart.fbx'
bpy.ops.export_scene.fbx(filepath=str(file),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',
    apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,bake_anim=False,use_triangles=True)
def bounds(o):
    points=[o.matrix_world@v.co for v in o.data.vertices]
    return [Vector([fn(p[i] for p in points) for i in range(3)]) for fn in (min,max)]
report={}
for o in [cart,sluice]:
    o.data.calc_loop_triangles()
    report[o.name]=dict(boundsBlender=[list(v) for v in bounds(o)],triangles=len(o.data.loop_triangles),
                        materials=[m.name for m in o.data.materials])
print(report,flush=True)
s.world=bpy.data.worlds.new('Soft light');s.world.color=(.42,.36,.5)
bpy.ops.object.light_add(type='SUN',rotation=(.5,-.54,-.6));bpy.context.object.data.energy=3
bpy.ops.object.camera_add();cam=bpy.context.object;s.camera=cam
cam.data.type='ORTHO';s.render.engine='BLENDER_EEVEE_NEXT';s.eevee.taa_render_samples=4
s.render.resolution_x=720;s.render.resolution_y=576;s.render.resolution_percentage=100
s.render.film_transparent=True
bpy.context.preferences.filepaths.save_version=0
for o,other in [(cart,sluice),(sluice,cart)]:
    o.hide_render=False;other.hide_render=True
    a,b=bounds(o);center=(a+b)*.5
    cam.data.ortho_scale=max((b-a).x,(b-a).y,(b-a).z*1.25)*1.21
    for label,pos in [('front',(0,-8,0)),('side',(8,0,0)),('back',(0,8,0)),('angle',(5,-7,4))]:
        cam.location=center+Vector(pos)
        cam.rotation_euler=(-Vector(pos)).to_track_quat('-Z','Y').to_euler()
        s.render.filepath=str(out/(o.name+'-'+label+'.png'))
        bpy.ops.render.render(write_still=True)
    if o==cart:
        other.hide_viewport=True
        bpy.ops.wm.save_as_mainfile(filepath=str(d/'PearCart.blend'),compress=True)
        other.hide_viewport=False
for path in (file,d.parent/'FBX/OC_Sluice.fbx'):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(path))
    o,=bpy.context.selected_objects
    expected=report[path.stem]
    assert len(o.data.polygons)==expected['triangles']
    assert len(o.material_slots)==len(expected['materials'])
    a,b=bounds(o)
    assert max(abs(v-w) for v,w in zip(b-a,Vector(expected['boundsBlender'][1])-Vector(expected['boundsBlender'][0])))<.002
(d/'verified.json').write_text(json.dumps(report,indent=2))
