"""What of a picture of a guard wears that player's colour: the cloth, the light on their edge, and what the echo makes glow.

Used by figures.py and TravelCard/runner.py. Every frame is a picture in the guard's own paint and a second one, the dye, that lies
on top of it in the game: tinted with the player's colour it gives the cloth the same colour as in the game (CloakArt.Strength),
and edge and echo all of it.
"""
import bpy
import numpy as np

STRENGTH = .72
# Every piece of cloth is a piece of its own in the model: how wide, and from where to where in height (m). The same as in cloak.py.
CLOTH = {"cloak": (.54, .43, 1.35), "hood": (.40, 1.37, 1.74), "cowl low": (.42, 1.23, 1.42), "cowl middle": (.38, 1.27, 1.45), "cowl high": (.28, 1.35, 1.47), "cape": (.66, 1.15, 1.38)}


def mark_cloth(body):
    """Writes 1 at every corner of the cloth and 0 at the rest, as the attribute Cloth."""
    mesh, place = body.data, body.matrix_world
    at = [place @ v.co for v in mesh.vertices]
    root = list(range(len(at)))

    def find(i):
        while root[i] != i:
            root[i] = root[root[i]]
            i = root[i]
        return i

    for edge in mesh.edges:
        root[find(edge.vertices[0])] = find(edge.vertices[1])
    pieces = {}
    for i in range(len(at)):
        pieces.setdefault(find(i), []).append(i)
    marks = mesh.attributes.new("Cloth", "FLOAT", "POINT")
    for name, (wide, low, high) in CLOTH.items():
        found = [p for p in pieces.values() if len(p) > 200
                 and abs(max(at[i].x for i in p) - min(at[i].x for i in p) - wide) < .02
                 and abs(min(at[i].z for i in p) - low) < .012 and abs(max(at[i].z for i in p) - high) < .012]
        assert len(found) == 1, (name, len(found))
        for i in found[0]:
            marks.data[i].value = 1


def mask_material(m, rim=None):
    """A second output for the material: red where the cloth is, green for the light on the edge. Returns (picture, mask) to link to the end."""
    nt = m.node_tree
    end = next(n for n in nt.nodes if n.type == "OUTPUT_MATERIAL")
    first = end.inputs[0].links[0].from_socket
    cloth, both, light = (nt.nodes.new(n) for n in ("ShaderNodeAttribute", "ShaderNodeCombineColor", "ShaderNodeEmission"))
    cloth.attribute_name = "Cloth"
    nt.links.new(cloth.outputs["Fac"], both.inputs[0])
    if rim is not None:
        nt.links.new(rim, both.inputs[1])
    nt.links.new(both.outputs[0], light.inputs[0])
    return lambda mask: nt.links.new(light.outputs[0] if mask else first, end.inputs[0])


def pixels(path):
    image = bpy.data.images.load(str(path), check_existing=False)
    a = np.empty(len(image.pixels), np.float32)
    image.pixels.foreach_get(a)
    a = a.reshape(image.size[1], image.size[0], 4)
    bpy.data.images.remove(image)
    return a


def write(path, a):
    image = bpy.data.images.new("Dye", a.shape[1], a.shape[0], alpha=True)
    image.alpha_mode = "STRAIGHT"
    image.pixels.foreach_set(np.clip(a, 0, 1).astype(np.float32).ravel())
    image.filepath_raw, image.file_format = str(path), "PNG"
    image.save()
    bpy.data.images.remove(image)


def compose(picture, mask, path):
    """The dye of a picture from its mask."""
    p, m = pixels(picture), pixels(mask)
    # The mask is black where nothing is; its edges are as soft as the picture's.
    all_ = np.clip(m[..., 1:2], 0, 1)
    cloth = np.clip(m[..., 0:1], 0, 1) * STRENGTH * (1 - all_)
    much = all_ + cloth
    paint = np.where(much > 1e-4, (all_ + cloth * p[..., :3]) / np.maximum(much, 1e-4), 1)
    write(path, np.concatenate([paint, much * p[..., 3:4]], -1))
