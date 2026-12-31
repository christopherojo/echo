from pathlib import Path
import bpy,sys
here=Path(__file__).resolve().parent
name='Tutorial'
if '--battle' in sys.argv:
    name='LostBattle'
    here=here/name
bpy.ops.wm.open_mainfile(filepath=str(here/(name+'.blend')))
sc=bpy.context.scene
sc.render.image_settings.file_format='FFMPEG'
sc.render.ffmpeg.format='MPEG4'
sc.render.ffmpeg.codec='H264'
sc.render.ffmpeg.constant_rate_factor='HIGH'
sc.render.ffmpeg.ffmpeg_preset='GOOD'
sc.render.filepath=str(here/(name+'.mp4'))
sc.render.use_file_extension=True
sc.render.fps=30
bpy.ops.render.render(animation=True)

