"""Separate 30 fps Mill Hare entrance. Existing six actions stay in MillRun."""
import bpy,json,math,random
from pathlib import Path
from mathutils import Vector
from math import sin,cos,pi
out=Path(__file__).resolve().parent
bpy.ops.wm.open_mainfile(filepath=str(out.parent/'MillRun.blend'))
sc=bpy.context.scene
rig,=[o for o in sc.objects if o.type=='ARMATURE']
body,=[o for o in sc.objects if o.type=='MESH' and o.find_armature()==rig]
origin=rig.location.copy()
rig.location=(0,0,0)
p=rig.pose.bones
rig.animation_data.action=bpy.data.actions['Idle']
sc.frame_set(1)
idle={b.name:b.matrix_basis.copy() for b in p}
entry=bpy.data.actions.new('Emerge')
rig.animation_data.action=entry
# Time, lift, pitch, ear sweep, head, front paw reach, planted toe height.
keys=[(0,-4,0,.3,0,0,-3.81),(6,-3.92,-.04,.32,0,0,-3.73),
 (12,-2.62,-.15,.02,-.09,-.2,-2.24),(16,-2.73,-.19,.18,0,-.34,-2.2),
 (23,-1.26,-.42,.53,-.1,-1.16,.17),(27,-.96,-.43,.62,.02,-.67,.19),
 (30,-.89,-.36,.8,.1,-.42,.19),(37,-.23,-.17,.98,.04,0,.19),
 (41,.05,-.035,.72,-.075,0,.19),(45,-.27,.075,1.07,.11,0,.19),
 (50,.012,-.012,.17,-.04,0,.19),(54,0,0,.32,0,0,.19)]
for f in range(55):
    for a,b in zip(keys,keys[1:]):
        if a[0]<=f<=b[0]:break
    t=(f-a[0])/(b[0]-a[0])
    u=t*t*(3-2*t)
    h,tilt,ear,head,reach,z=[x+(y-x)*u for x,y in zip(a[1:],b[1:])]
    for bone in p:bone.matrix_basis=idle[bone.name]
    p['Root'].location.y=h
    p['Body'].rotation_euler.x=tilt
    p['Head'].rotation_euler.x=head
    bpy.context.view_layer.update()
    for s,tag in [(-1,'L'),(1,'R')]:
        p['Ear'+tag].rotation_euler.x=-ear+s*.095*sin(pi*f/54)*sin(.35*f)
        for kind,y,side in [('Fore',-1.16,1),('Hind',1.13,-1)]:
            upper,lower,paw=[p[kind+k+tag] for k in ('','Shin','Paw')]
            if kind=='Fore' and f<23:
                upper.rotation_euler.x=reach+s*.11*sin(pi*f/27)
                lower.rotation_euler.x=-.19*sin(pi*f/27)
            else:
                dest=z if kind=='Fore' else min(.19,.19+h+.18)
                v=Vector((upper.head.x,y,dest))-upper.head
                def rest(b,c):return c.bone.head_local-b.bone.head_local
                e,g=rest(upper,lower),rest(lower,paw)
                d=v.length
                def angle(l,r):return math.acos(max(-1,min(1,(l*l+d*d-r*r)/(2*l*d))))
                phi=math.atan2(v.y,-v.z)
                upper.rotation_euler.x=phi+side*angle(e.yz.length,g.yz.length)-math.atan2(e.y,-e.z)-tilt
                lower.rotation_euler.x=phi-side*angle(g.yz.length,e.yz.length)-math.atan2(g.y,-g.z)-tilt-upper.rotation_euler.x
                if kind=='Fore' and f<29:
                    blend=(f-23)/6
                    upper.rotation_euler.x=reach*(1-blend)+upper.rotation_euler.x*blend
                    lower.rotation_euler.x*=blend
            paw.rotation_euler.x=-tilt-upper.rotation_euler.x-lower.rotation_euler.x
    if f==54:
        for bone in p:bone.matrix_basis=idle[bone.name]
    for bone in p:
        for prop in ('location','rotation_euler'):bone.keyframe_insert(prop,frame=f+1)
for curve in entry.fcurves:
    for key in curve.keyframe_points:key.interpolation='LINEAR'
def export(name,objects,animate):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects:o.select_set(True)
    bpy.context.view_layer.objects.active=objects[0]
    bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,add_leaf_bones=False,
        axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_anim=animate,
        bake_anim_use_all_actions=animate,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0)
sc.frame_start=1;sc.frame_end=55;sc.render.fps=30;sc.frame_set(1)
for ac in list(bpy.data.actions):
    if ac!=entry:bpy.data.actions.remove(ac)
export('MillHareEntry',[rig,body],True)
random.seed(39)
rocks=[]
for i in range(34):
    a=i*2*pi/34
    r=random.uniform(.91,1.12)
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=1,location=(1.45*r*cos(a),1.93*r*sin(a),.015))
    o=bpy.context.object
    o.scale=(random.uniform(.18,.36),random.uniform(.18,.31),random.uniform(.07,.23))
    o.rotation_euler.z=a
    if i<3:
        m=bpy.data.materials.new(['Earth','Shale','Clay'][i])
        m.diffuse_color=[(.18,.115,.105,1),(.29,.225,.23,1),(.38,.23,.135,1)][i]
    o.data.materials.append(bpy.data.materials[['Earth','Shale','Clay'][i%3]])
    rocks.append(o)
bpy.ops.object.select_all(action='DESELECT')
for o in rocks:o.select_set(True)
bpy.ops.object.join()
mound=bpy.context.object;mound.name='BurrowRim'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
export('BurrowRim',[mound],False)
rig.location=origin;mound.location=origin
for f,z in [(0,-.26),(6,-.19),(12,-.06),(23,.02),(45,0),(54,-.26)]:
    mound.location.z=z;mound.keyframe_insert('location',frame=f+1)
sc.camera=bpy.data.objects['Hare']
sc.camera.data.lens=23
sc.render.resolution_percentage=60
sc.render.engine='CYCLES';sc.cycles.samples=3
bpy.context.preferences.filepaths.save_version=0
sc.frame_set(28)
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Entry.blend'),compress=True)
for f in (0,12,23,27,37,45,54):
    if f==27 or not (out/f'entry-{f:02}.png').exists():
        sc.frame_set(f+1);sc.render.filepath=str(out/f'entry-{f:02}.png')
        bpy.ops.render.render(write_still=True)
sc.render.engine='BLENDER_EEVEE_NEXT';sc.eevee.taa_render_samples=4
sc.render.image_settings.file_format='FFMPEG'
sc.render.ffmpeg.format='MPEG4';sc.render.ffmpeg.codec='H264'
sc.render.filepath=str(out/'Emerge.mp4')
bpy.ops.render.render(animation=True)
