"""Trees, flowers and other round things that the lands' own files don't have."""
import numpy as np

from scenes import V, sheet, stick
from stagekit import Matrix, bpy, lin, toon


def ball(s, at, size, colour, turn=0., detail=2, rough=0., seed=0, glow=0.):
    """A round thing with flat sides: leaves, a stone, a flower's head."""
    kept = s.__dict__.setdefault("balls", {})
    if detail not in kept:
        import bmesh
        b = bmesh.new()
        bmesh.ops.create_icosphere(b, subdivisions=detail, radius=1)
        kept[detail] = bpy.data.meshes.new("Ball")
        b.to_mesh(kept[detail])
        b.free()
    data = kept[detail].copy()
    if rough:
        q = np.random.default_rng(seed)
        for v in data.vertices:
            v.co *= 1 + q.uniform(-rough, rough)
    paint = (colour, glow, s.look.__name__ if isinstance(s.look, type) else id(s.look))
    if paint not in kept:
        kept[paint] = toon(bpy.data.materials.new("Ball"), s.look, lin(colour), glow=glow)
    data.materials.append(kept[paint])
    o = s.link(bpy.data.objects.new("Ball", data))
    o.matrix_world = Matrix.Translation(V(at)) @ Matrix.Rotation(np.radians(turn), 4, "Y") @ Matrix.Diagonal((*((size,) * 3 if isinstance(size, (int, float)) else size), 1))
    return o


def tree(s, x, y, tall, seed=0, leaves=("4f8f4a", "6fae52", "8cc45c"), z=None):
    q = np.random.default_rng(seed)
    z = s.ground(x, y) if z is None else z
    lean = V((q.uniform(-.1, .1), q.uniform(-.1, .1), 1))
    out = [stick(s, [V((x, y, z - .2)), V((x, y, z)) + lean * tall * .35, V((x, y, z)) + lean * tall * .7], tall * .045, "6b4a36", r1=tall * .02)]
    for k in range(5):
        a, r = q.uniform(0, 6.28), tall * (.16 if k else 0)
        out.append(ball(s, V((x, y, z)) + lean * tall * (.72 + .10 * (k % 3)) + V((np.cos(a) * r, np.sin(a) * r, 0)), (tall * q.uniform(.17, .25), tall * q.uniform(.17, .25), tall * q.uniform(.12, .17)), leaves[k % len(leaves)], rough=.10, seed=seed * 7 + k))
    return out


def flowers(s, x, y, wide, deep, count, seed=0, tall=(.10, .34), colours=("f7f0e4", "ffc6da", "ffd86a", "c9a4ff", "ff9f86"), z=None):
    q, out = np.random.default_rng(seed), []
    z = s.ground(x, y) if z is None else z
    for k in range(count):
        a, b, h = x + q.uniform(-wide, wide), y + q.uniform(-deep, deep), q.uniform(*tall)
        top = V((a + q.uniform(-.05, .05), b, z + h))
        out.append(stick(s, [V((a, b, z - .05)), top], .012, "4d8a44"))
        c = colours[k % len(colours)]
        for i in range(5):
            w = 2 * np.pi * i / 5
            out.append(ball(s, top + V((np.cos(w) * .045, -.01, np.sin(w) * .045)), (.036, .016, .036), c, detail=1))
        out.append(ball(s, top + V((0, .02, 0)), .024, "ffd86a", detail=1))
        for side in (-1, 1):
            out.append(sheet(s, "Leaf", "5c9c4c", [(a, b, z), (a + side * .05, b, z + h * .35), (a + side * .10, b, z + h * .62), (a + side * .03, b, z + h * .3)]))
    return out
