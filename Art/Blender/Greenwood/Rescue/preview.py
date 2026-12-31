from pathlib import Path
import bpy
from mathutils import Vector
root=Path(__file__).parent
bpy.ops.wm.open_mainfile(filepath=str(root/'Rescue.blend'))
sc=bpy.context.scene
sc.cycles.samples=1;sc.cycles.max_bounces=1
sc.render.resolution_percentage=40
sc.render.fps=15;sc.frame_end=76
for a in bpy.data.actions:
 for c in a.fcurves:
  for k in c.keyframe_points:
   k.co.x=1+(k.co.x-1)*.5
   k.interpolation='LINEAR'
  c.update()
cam=sc.camera
cam.location=(9.76,9.6,3.86)
cam.rotation_euler=(Vector((8.22,15.4,1.06))-cam.location).to_track_quat('-Z','Y').to_euler()
sc.render.image_settings.file_format='FFMPEG';sc.render.ffmpeg.format='MPEG4';sc.render.ffmpeg.codec='H264'
sc.render.filepath=str(root/'Rescue.mp4')
bpy.ops.render.render(animation=True)
