from pathlib import Path
import bpy,json,math
from mathutils import Vector as V
root=Path(__file__).parent
bpy.ops.wm.open_mainfile(filepath=str(root.parent/'DryTideV2/Breaker.blend'))
s=bpy.context.scene
for o in s.objects:
 if 'Warning' in o.name:o.hide_render=o.hide_viewport=True
boats=[o for o in s.objects if 'Skiff' in o.name]
print([o.name for o in boats])
boat=boats[0]
boat.hide_render=boat.hide_viewport=False
boat.animation_data_clear()
init=boat.matrix_world.copy()
boat.rotation_mode='XYZ'
rest=init.to_euler('XYZ')
for f,x,h,roll,turn in [(1,8.32,.83,0,-8),(14,8.32,.87,3,-8),(20,8.42,1.43,12,-9),(26,9.32,1.74,19,-11),(43,12.18,1.55,6,-3),(61,15.28,1.42,-9,8),(67,16.45,1.22,-14,12),(72,17.9,.91,-16,9),(76,18.45,.95,0,0),(81,18.28,1.04,6,-2),(91,18.45,.95,0,0)]:
 boat.location=(x,379.5,h)
 boat.rotation_euler=(rest.x,rest.y+math.radians(roll),rest.z+math.radians(turn))
 for k in ['location','rotation_euler']:boat.keyframe_insert(k,frame=f)
boat.animation_data.action.name='FirstSurge'
track=[]
for f in range(1,92):
 s.frame_set(f);x,z,y=boat.location
 track.append([f,round(x,4),round(y,4),round(z,4),round(math.degrees(boat.rotation_euler.y)-math.degrees(rest.y),3),round(math.degrees(boat.rotation_euler.z)-math.degrees(rest.z),3)])
assert max(abs(boat.matrix_world[i][j]-init[i][j]) for i in range(4) for j in range(4))<.001
assert max(r[4] for r in track)>18
assert all(abs(track[i][1]-(8+(i-18)/6))<.51 for i in range(18,67))
assert all(abs(track[-1][i+1]-v)<.001 for i,v in enumerate([18.45,.95,379.5]))
(root/'FirstSurge.json').write_text(json.dumps(track))
s.camera.location=(11,366,10);s.camera.data.lens=29;s.camera.rotation_euler=(V((13,379.5,1.5))-s.camera.location).to_track_quat('-Z','Y').to_euler()
s.render.image_settings.file_format='PNG';s.cycles.samples=2
for f in (14,43,76):
 s.frame_set(f);s.render.filepath=str(root/f'Surge{f}.png');bpy.ops.render.render(write_still=True)
s.frame_set(1)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'FirstSurge.blend'),compress=True)
print('PASS')
