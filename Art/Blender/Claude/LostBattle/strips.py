"""Pictures of the fight from the game's camera: 29 degrees down, 20 m away, 40 degrees from top to bottom."""
import math
import os

import bpy
import numpy as np
from mathutils import Vector


def court(scene):
    """Bare stone with lines a metre apart, so a sliding foot shows."""
    def stone(name, colour):
        m = bpy.data.materials.new(name)
        m.use_nodes = True
        shader = m.node_tree.nodes["Principled BSDF"]
        shader.inputs["Base Color"].default_value = (*colour, 1)
        shader.inputs["Roughness"].default_value = 1
        return m

    slab, line = stone("Court", (.36, .33, .34)), stone("Line", (.27, .25, .27))
    bpy.ops.mesh.primitive_plane_add(size=60)
    bpy.context.object.data.materials.append(slab)
    for k in range(-9, 10):
        for long in (0, 1):
            bpy.ops.mesh.primitive_plane_add(size=1, location=(0, k, .002) if long else (k, 0, .002))
            bpy.context.object.scale = (20, .02, 1) if long else (.02, 20, 1)
            bpy.context.object.data.materials.append(line)
    scene.render.use_freestyle = False
    scene.render.film_transparent = False
    scene.world.color = (.3, .27, .36)
    scene.eevee.taa_render_samples = 4
    bpy.data.objects["Key"].rotation_euler = (.7, .5, -.6)


def strips(scene, frames, args):
    out, close = args[0], "close" in args
    os.makedirs(out, exist_ok=True)
    nums = [int(a) for a in args[1:] if a.isdigit()]
    first, last, step = nums if len(nums) == 3 else (0, len(frames[0]) - 1, 8)
    court(scene)
    # The camera stands south of the fight (+X here) and looks north; the court's +Y runs to the right.
    cam = scene.camera
    for c in list(cam.constraints):
        cam.constraints.remove(c)
    cam.data.type, cam.data.sensor_fit = "PERSP", "VERTICAL"
    down = math.radians(29 if not close else 14)
    w, h = (720, 300) if not close else (560, 420)
    # From the game: a cut-out at the size it has on a screen 1080 lines high.
    cam.data.angle_y = 2 * math.atan(math.tan(math.radians(20)) * h / 1080) if not close else math.radians(10)
    scene.render.resolution_x, scene.render.resolution_y, scene.render.resolution_percentage = w, h, 100
    pick = list(range(first, last + 1, step))
    cols = 3 if not close else 4
    per = cols * (7 if not close else 4)
    for sheet in range(0, len(pick), per):
        some = pick[sheet:sheet + per]
        rows = math.ceil(len(some) / cols)
        page = np.ones((rows * h, cols * w, 4), dtype=np.float32)
        for k, f in enumerate(some):
            scene.frame_set(f)
            mid = (frames[0][f]["pelvis"].translation + frames[1][f]["pelvis"].translation) / 2
            focus = Vector((mid.x, mid.y, .85))
            cam.location = focus + 20 * Vector((math.cos(down), 0, math.sin(down)))
            cam.rotation_euler = (focus - cam.location).to_track_quat("-Z", "Y").to_euler()
            path = os.path.join(out, "_f.png")
            scene.render.filepath = path
            bpy.ops.render.render(write_still=True)
            img = bpy.data.images.load(path)
            px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
            bpy.data.images.remove(img)
            # The frame's number as notches, hundreds on top: no fonts needed.
            for d, digit in enumerate(f"{f:03d}"):
                for n in range(int(digit)):
                    px[h - 12 - d * 9:h - 6 - d * 9, 5 + n * 7:10 + n * 7, :3] = (1, .9, .2)
            r, c = divmod(k, cols)
            page[(rows - 1 - r) * h:(rows - r) * h, c * w:(c + 1) * w] = px
        image = bpy.data.images.new("page", cols * w, rows * h, alpha=False)
        image.pixels = page.ravel()
        name = f"{'close' if close else 'game'}_{some[0]:03d}.jpg"
        image.filepath_raw = os.path.join(out, name)
        image.file_format = "JPEG"
        image.save()
        print("STRIP", name, some)
    os.remove(os.path.join(out, "_f.png"))
