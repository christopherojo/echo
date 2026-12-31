"""Saltcoast one-shot release and work loops. Blender 4.2."""
import bpy,json,math
from pathlib import Path
from math import sin,pi
from mathutils import Vector
root=Path(__file__).resolve().parent
bpy.ops.wm.open_mainfile(filepath=str(root.parent/'Market'/'Market.blend'))
s=bpy.context.scene;s.render.fps=30;s.frame_start=1;s.frame_end=330
refs={};events={}
def smooth(v):
 v=max(0,min(1,v));return v*v*(3-2*v)
for name in ('Fishmonger','Porter'):
 rig=next(o for o in s.objects if o.type=='ARMATURE' and o.name.startswith(name))
 start=rig.matrix_world.copy()
 old=rig.animation_data.action;old.use_fake_user=True
 rest={}
 for f in (1,46):
  s.frame_set(f)
  rest[f]={b.name:tuple(b.rotation_euler) for b in rig.pose.bones}
 port=name=='Porter'
 def pose(kind,t):
  p={n:list(v) for n,v in rest[1].items()}
  if kind=='Resume':
   for bone in p:
    delay={'Head':0,'Torso':8,'ArmL':14,'WristL':21}.get(bone,9)
    q=smooth((t-delay)/(31 if port else 26))
    p[bone]=[a*(1-q)+b*q for a,b in zip(rest[46][bone],p[bone])]
   p['Head'][0]+=.23*sin(pi*smooth((t-6)/18))
   p['Torso'][0]+=.07*sin(pi*smooth((t-19)/29))
   if port:p['ArmL'][0]+=.28*sin(pi*smooth((t-5)/15))
  else:
   phase=t/90
   def lift(a,b,c):return smooth((phase-a)/(b-a))*(1-smooth((phase-b)/(c-b)))
   if port:
    effort=lift(.08,.39,.78)
    p['Torso'][0]+=.18*lift(.01,.17,.4)-.19*lift(.21,.5,.94)
    p['Torso'][1]+=.37*lift(.25,.64,.98)
    p['ArmL'][0]+=.58*effort;p['ArmR'][0]+=.62*effort
    p['WristR'][0]+=.27*lift(.14,.41,.84)
    p['Head'][1]+=.3*lift(.14,.47,.86)
   else:
    pull=lift(.03,.31,.56)+.64*lift(.55,.74,.98)
    p['Torso'][0]+=.115*pull
    p['ArmR'][0]+=.41*pull;p['ArmL'][0]+=.19*pull
    p['WristR'][0]+=.45*(lift(.21,.4,.58)+lift(.68,.82,.99))
    p['Head'][1]-=.27*lift(.2,.53,.9)
  return p
 def bake(label,frames):
  a=bpy.data.actions.new(name+'_'+label);a.use_fake_user=True
  rig.animation_data.action=a
  for f,p in enumerate(frames,1):
   for b in rig.pose.bones:
    b.rotation_mode='XYZ';b.rotation_euler=p[b.name];b.keyframe_insert('rotation_euler',frame=f)
  return a
 work=[pose('Work',f) for f in range(91)]
 resume=[pose('Resume',f) for f in range(61)]
 assert resume[0]==rest[46] or all(tuple(v)==rest[46][k] for k,v in resume[0].items())
 assert max(abs(x-y) for n in work[0] for x,y in zip(resume[-1][n],work[0][n]))<1e-6 and work[0]==work[-1]
 resume[-1]=work[0]
 rig.matrix_world=__import__('mathutils').Matrix.Identity(4)
 for label,frames in [('Resume',resume),('Work',work)]:
  a=bake(label,frames)
  refs[a.name]=[]
  for f in range(1,len(frames)+1):
   s.frame_set(f)
   refs[a.name].append([list(rig.pose.bones[b].tail) for b in ['Head','WristL','WristR','ShinL','ShinR']])
  bpy.ops.object.select_all(action='DESELECT');rig.select_set(True);bpy.context.view_layer.objects.active=rig
  s.frame_end=len(frames)
  bpy.ops.export_scene.fbx(filepath=str(root/'FBX'/(a.name+'.fbx')),use_selection=True,object_types={'ARMATURE'},add_leaf_bones=False,apply_scale_options='FBX_SCALE_UNITS',bake_anim_use_all_actions=False,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0)
 s.frame_end=330
 rig.matrix_world=start
 rig.animation_data.action=old
 warning=[]
 for f in range(1,47):
  s.frame_set(f);warning.append({b.name:tuple(b.rotation_euler) for b in rig.pose.bones})
 delay=9 if port else 0
 timeline=work[:90]+[work[0]]*delay+warning+[warning[-1]]*(44-delay)+resume[:60]+work[:90]
 assert len(timeline)==330
 bake('QuayStudy',timeline)
for f,n in [(1,'Work'),(91,'Bell'),(100,'Porter turns'),(181,'Return only after reward'),(241,'Work resumes')]:
 s.timeline_markers.new(n,frame=f)
s.cycles.samples=2;s.render.resolution_percentage=62
s.camera=bpy.data.objects['Quay']
s.camera.location=(12,309,6.5)
s.camera.rotation_euler=(Vector((11,317,1))-s.camera.location).to_track_quat('-Z','Y').to_euler()
s.camera.data.lens=25
for f in [32,134,199,285]:
 s.frame_set(f);s.render.filepath=str(root/f'Quay{f}.png');bpy.ops.render.render(write_still=True)
s.frame_set(1);bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'QuayStudy.blend'),compress=True)
for name,path in refs.items():
 bpy.ops.wm.read_factory_settings(use_empty=True);s=bpy.context.scene;s.render.fps=30
 bpy.ops.import_scene.fbx(filepath=str(root/'FBX'/(name+'.fbx')),anim_offset=0)
 arm=next(o for o in s.objects if o.type=='ARMATURE')
 a=arm.animation_data.action
 print(name,a.frame_range,len(path),flush=True)
 assert round(a.frame_range[1]-a.frame_range[0])+1==len(path)
 errors=[]
 for i,row in enumerate(path):
  s.frame_set(i+round(a.frame_range[0]))
  for b,v in zip(['Head','WristL','WristR','ShinL','ShinR'],row):
   errors.append((arm.matrix_world@arm.pose.bones[b].matrix@Vector((0,.13,0))-Vector(v)).length)
 print(name,len(path),max(errors));assert max(errors)<.005
 events[name]=dict(samples=len(path),maxError=max(errors))
(root/'checks.json').write_text(json.dumps(events,indent=2))
