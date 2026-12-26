"""Shared modelling helpers for Claude's places (MillCourt, WarFront, Market).

Coordinates are the game's: x east, y up, z north, metres. Every solid is one white toon material times painted vertex
colour ("Shade"). Leaves, cloth and petals are the same without the ink outline. Everything draws on Python's global random
numbers, so the order of calls in a build file is part of its shape.
"""
import bpy, bmesh, math, random
from mathutils import Vector as V, Matrix, noise
from math import sin, cos, pi, radians, degrees

def lin(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return V([x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in c])

STONE = [lin(h) for h in ("b9a799", "ad9c91", "bfad9d", "a4948d", "b29e99")]

FLAG = [lin(h) for h in ("b5a699", "ab9d92", "bcad9e", "a2958e", "b1a19b")]

DIRT, MOSS, MOSS_LIT = lin("55483f"), lin("6d7440"), lin("8c9450")

WOOD = [lin(h) for h in ("8a6550", "7a5746", "956f58", "6f4e40")]

BRASS, BRASS_LIT = lin("c8963f"), lin("efc56e")

PINK = [lin(h) for h in ("f59db4", "f7b3c4", "ee86a4", "fbc9d3", "e77796")]

BARK = [lin(h) for h in ("5d4140", "523838", "684a46")]

FOAM = lin("eaf6f8")

WHITE = V((1, 1, 1))

# The coast: Saltcoast and the road to it.
GRASS = [lin(h) for h in ("8f9b48", "7d8b41", "a3a855", "69793b")]
ROCK = [lin(h) for h in ("b8aa98", "a99c8c", "c6b8a4", "9b9088")]
CREAM = [lin(h) for h in ("ddd0ba", "d2c4af", "e6dac5")]
TIMBER = [lin(h) for h in ("7d5a42", "6d4c38", "8c674c", "5f4232")]
IVY = [lin("6f8a3c"), lin("87a049"), lin("567033")]
BLOOM = [lin("d6489a"), lin("e566ae"), lin("bf3b88"), lin("ee86c0")]
ROPE, IRON = lin("cdb488"), lin("4a4650")

class Module:
    def __init__(self, name, material):
        self.name, self.material = name, material
        self.verts, self.faces, self.colors, self.uvs = [], [], [], []

    def add(self, points, faces, colors, uvs=None):
        """
        points in game space; faces as index lists, clockwise seen from outside (game space is left-handed, so they turn
        over here); colors per face: one colour or one per corner.
        """
        base = len(self.verts)
        self.verts += [V((-p[0], -p[2], p[1])) for p in points]
        for i, f in enumerate(faces):
            f = f[::-1]
            self.faces.append([base + k for k in f])
            c = colors[i]
            self.colors += [c] * len(f) if isinstance(c, V) else list(c)[::-1]
            self.uvs += [uvs[k] for k in f] if uvs else [(0, 0)] * len(f)

    def tris(self):
        return sum(len(f) - 2 for f in self.faces)

    def build(self):
        # Of two faces on the same corners Blender keeps only the first (validate() below). A second side needs points of its own.
        seen, lost = set(), 0
        for f in self.faces:
            corners = frozenset(f)
            lost += corners in seen
            seen.add(corners)
        if lost:
            print(f"[{self.name}] {lost} faces lie on the corners of an earlier one and are dropped: seen from one side only")
        me = bpy.data.meshes.new(self.name)
        me.from_pydata(self.verts, [], self.faces)
        me.materials.append(self.material)
        color = me.color_attributes.new("Shade", "FLOAT_COLOR", "CORNER")
        uv = me.uv_layers.new(name="UVMap")
        for i, c in enumerate(self.colors):
            color.data[i].color = (*[max(0, min(1, x)) for x in c], 1)
            uv.data[i].uv = self.uvs[i]
        me.validate()
        o = bpy.data.objects.new(self.name, me)
        bpy.context.scene.collection.objects.link(o)
        return o

def material(name, h):
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*lin(h), 1)
    return m

SUN = V((-.35, .85, -.4)).normalized()

def solid(module, bm, tint, bevel=.03, ao=.28, jitter=.06, moss=0., edge=.16):
    """Paints and stores a closed bmesh (in game space): lit tops, worn light edges, darker feet, moss on top."""
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    worn = set()
    if bevel > 0:
        sharp = [e for e in bm.edges if e.is_manifold and e.calc_face_angle(0) > radians(30)]
        worn = set(bmesh.ops.bevel(bm, geom=sharp, offset=bevel, segments=1, affect="EDGES", clamp_overlap=True)["faces"])
    bm.normal_update()
    ys = [v.co.y for v in bm.verts]
    low, span = min(ys), max(.01, max(ys) - min(ys))
    points = [v.co.copy() for v in bm.verts]
    index = {v: i for i, v in enumerate(bm.verts)}
    faces, colors = [], []
    for f in bm.faces:
        ring = [l.vert for l in f.loops]
        tone = .78 + .2 * max(0, f.normal.dot(SUN)) + random.uniform(-jitter, jitter)
        if f in worn:
            tone += edge
        corner = []
        for v in ring:
            c = tint * (tone * (1 - ao * (1 - (v.co.y - low) / span) ** 1.5))
            green = moss * max(0, f.normal.y) + moss * .5 * (v.co.y - low < .12 * span)
            green = min(1, max(0, green + noise.noise(v.co * 1.7) * .6 * (moss > 0)))
            corner.append(c.lerp(MOSS_LIT if f.normal.y > .5 else MOSS, green * .75))
        faces.append([index[v] for v in ring])
        colors.append(corner)
    module.add(points, faces, colors)
    bm.free()

def hull(module, points, tint, **kw):
    bm = bmesh.new()
    for p in points:
        bm.verts.new(p)
    r = bmesh.ops.convex_hull(bm, input=bm.verts)
    bmesh.ops.delete(bm, geom=list({g for g in r["geom_interior"] + r["geom_unused"] if isinstance(g, bmesh.types.BMVert)}), context="VERTS")
    bmesh.ops.dissolve_limit(bm, angle_limit=radians(3), verts=bm.verts, edges=bm.edges)
    solid(module, bm, tint, **kw)

def frame(at, yaw=0., pitch=0., roll=0.):
    """Game-space placement; yaw turns z toward x, like Unity."""
    turn = Matrix.Rotation(radians(yaw), 3, "Y") @ Matrix.Rotation(radians(pitch), 3, "X") @ Matrix.Rotation(radians(roll), 3, "Z")
    at = V(at)
    return lambda p: turn @ V(p) + at

def stone(module, at, size, yaw=0., rough=.05, chips=2, tint=None, pitch=0., roll=0., **kw):
    """A rough-cut block: a box with every corner nudged and a few knocked off."""
    put = frame(at, yaw, pitch, roll)
    w, h, d = (s * .5 for s in size)
    r = min(rough, min(w, h, d) * .45)
    points = []
    corners = [(x, y, z) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]
    knocked = random.sample(corners, chips)
    for c in corners:
        p = V((c[0] * w, c[1] * h, c[2] * d)) + V([random.uniform(-r, r) for _ in range(3)])
        if c in knocked:
            for axis, half in enumerate((w, h, d)):
                q = p.copy()
                q[axis] -= c[axis] * half * random.uniform(.22, .55)
                points.append(q)
        else:
            points.append(p)
    hull(module, [put(p) for p in points], tint or random.choice(STONE), **kw)

def box(module, at, size, yaw=0., tint=BRASS, pitch=0., roll=0., bevel=.012, **kw):
    put = frame(at, yaw, pitch, roll)
    w, h, d = (s * .5 for s in size)
    hull(module, [put((x * w, y * h, z * d)) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)], tint, bevel=bevel, **kw)

def ring_points(a, b, ra, rb, n, squash=1., spin=0.):
    a, b = V(a), V(b)
    d = (b - a).normalized()
    x = d.cross(V((0, 1, 0)) if abs(d.y) < .9 else V((0, 0, 1))).normalized()
    y = d.cross(x)
    loop = lambda c, r: [c + (x * cos(spin + 2 * pi * i / n) + y * sin(spin + 2 * pi * i / n) * squash) * r for i in range(n)]
    return loop(a, ra) + loop(b, rb)

def tube(module, a, b, ra, rb, tint, n=8, **kw):
    hull(module, ring_points(a, b, ra, rb, n), tint, **kw)

def lump(module, at, radius, tint, squash=.7, n=9, **kw):
    at = V(at)
    points = []
    for _ in range(n * 2):
        d = V([random.gauss(0, 1) for _ in range(3)]).normalized() * radius * random.uniform(.82, 1)
        points.append(at + V((d.x, d.y * squash, d.z)))
    hull(module, points, tint, **kw)

def polar(degrees_, r, y=0.):
    a = radians(degrees_)
    return V((cos(a) * r, y, sin(a) * r))

def facing(degrees_):
    """The yaw that turns a piece's +z outward, away from the centre, at this bearing (0 = east, 90 = north)."""
    return 90 - degrees_

def clip(poly, n, d):
    """The part of a convex polygon where p.n <= d (2D)."""
    out = []
    for i, p in enumerate(poly):
        q = poly[(i + 1) % len(poly)]
        dp, dq = p[0] * n[0] + p[1] * n[1] - d, q[0] * n[0] + q[1] * n[1] - d
        if dp <= 0:
            out.append(p)
        if dp * dq < 0:
            t = dp / (dp - dq)
            out.append((p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t))
    return out

def area(poly):
    return .5 * sum(poly[i - 1][0] * p[1] - p[0] * poly[i - 1][1] for i, p in enumerate(poly))

def inset(poly, by):
    out = list(poly)
    for i, p in enumerate(poly):
        q = poly[(i + 1) % len(poly)]
        dx, dz = q[0] - p[0], q[1] - p[1]
        length = math.hypot(dx, dz)
        if length < 1e-5:
            continue
        n = (dz / length, -dx / length)   # outward for a counter-clockwise polygon
        out = clip(out, n, p[0] * n[0] + p[1] * n[1] - by)
        if len(out) < 3:
            return []
    return out

def flag(poly, tint, module, damp=lambda p: 0):
    """One flagstone: a flat top just under y 0, a worn slope round it and a skirt into the joint."""
    poly = inset(poly, random.uniform(.018, .035))
    if len(poly) < 3 or area(poly) < .03:
        return
    top = inset(poly, .045)
    if len(top) != len(poly):
        top = [(p[0] + (sum(q[0] for q in poly) / len(poly) - p[0]) * .07, p[1] + (sum(q[1] for q in poly) / len(poly) - p[1]) * .07) for p in poly]
    y = random.uniform(-.022, -.002)
    n = len(poly)
    lean = [random.uniform(-.005, .003) for _ in range(n)]
    points = [V((p[0], y + lean[i], p[1])) for i, p in enumerate(top)] + [V((p[0], y - .03, p[1])) for p in poly] + [V((p[0], y - .16, p[1])) for p in poly]
    tone = random.uniform(.84, 1.02)
    def shade(p, dirt):
        grime = noise.noise(V((p.x * .55, 3, p.z * .55))) * .14
        c = tint * (tone + grime) * (1 - dirt)
        green = max(0, damp(p) + noise.noise(V((p.x, 9, p.z))) * .7)
        return c.lerp(MOSS, min(.45, green * .4))
    centre = V((sum(p[0] for p in top) / n, y, sum(p[1] for p in top) / n))
    faces, colors = [], []
    k = len(points)
    points.append(centre)
    for i in range(n):
        j = (i + 1) % n
        faces.append([k, j, i]); colors.append([shade(centre, 0), shade(points[j], .07), shade(points[i], .07)])
        faces.append([i, j, n + j, n + i]); colors.append([shade(points[i], -.10), shade(points[j], -.10), shade(points[n + j], .22), shade(points[n + i], .22)])
        faces.append([n + i, n + j, 2 * n + j, 2 * n + i]); colors.append([shade(points[n + i], .45)] * 2 + [shade(points[n + i], .7)] * 2)
    module.add(points, faces, colors)

def paving(poly, across, tints=FLAG, size=(.75, 2.3), askew=9, **kw):
    """Cuts the floor in two, and again, a little askew each time: courses of long stones, none of them alike."""
    if area(poly) < random.uniform(*size):
        flag(poly, random.choice(tints), **kw)
        return
    turn = radians(random.uniform(-askew, askew)) + (pi / 2 if across else 0)
    n = (cos(turn), sin(turn))
    reach = [p[0] * n[0] + p[1] * n[1] for p in poly]
    low, high = min(reach), max(reach)
    d = low + (high - low) * random.uniform(.38, .62)
    for half in (clip(poly, n, d), clip(poly, (-n[0], -n[1]), -d)):
        if len(half) >= 3 and area(half) > .02:
            wide = max(p[0] for p in half) - min(p[0] for p in half)
            deep = max(p[1] for p in half) - min(p[1] for p in half)
            paving(half, across=deep * 1.35 > wide, tints=tints, size=size, askew=askew, **kw)

def joint(p):
    return DIRT.lerp(MOSS, max(0, min(1, .3 + noise.noise(V((p.x * .5, 0, p.z * .5))) * 1.4 + math.hypot(p.x, p.z) / 30)))

def arc(module, a, b, r, width, y, height, tint, steps):
    points, faces = [], []
    for i in range(steps + 1):
        t = a + (b - a) * i / steps
        points += [polar(t, r - width / 2, y - height), polar(t, r - width / 2 + .02, y), polar(t, r + width / 2 - .02, y), polar(t, r + width / 2, y - height)]
    colors = []
    for i in range(steps):
        k = i * 4
        for j, c in ((0, BRASS_LIT), (1, tint), (2, BRASS * .7)):
            faces.append([k + j + 4, k + j + 5, k + j + 1, k + j]); colors.append(c)
    for k, flip in ((0, True), (steps * 4, False)):
        f = [k, k + 1, k + 2, k + 3]
        faces.append(f if flip else f[::-1]); colors.append(BRASS * .75)
    module.add(points, faces, colors)

class Moved:
    """Writes into another module, shifted."""
    def __init__(self, module, by):
        self.module, self.by = module, V(by)
    def add(self, points, faces, colors):
        self.module.add([V(p) + self.by for p in points], faces, colors)

def tuft(module, at, size, blades, tints=(MOSS, MOSS_LIT), back=False):
    """Grass. Each blade is one sheet. back: a second one on its other side, for a material that hides back faces."""
    at = V(at)
    for _ in range(blades):
        a, lean = random.uniform(0, 2 * pi), random.uniform(.25, .85)
        d, side = V((cos(a), 0, sin(a))), V((-sin(a), 0, cos(a)))
        tall = size * random.uniform(.6, 1.15)
        root = at + d * size * .12
        mid = root + V((0, tall * .6, 0)) + d * tall * lean * .3
        tip = root + V((0, tall, 0)) + d * tall * lean
        w = size * .11
        c = tints[0].lerp(tints[1], random.random())
        points = [root - side * w, root + side * w, mid + side * w * .8, mid - side * w * .8, tip]
        dark, light = c * .7, c * 1.15
        faces = [[0, 1, 2, 3], [3, 2, 4]]
        colors = [[(dark if k < 2 else c if k < 4 else light) for k in f] for f in faces]
        module.add(points, faces, colors)
        if back:
            module.add(points, [f[::-1] for f in faces], [c[::-1] for c in colors])

def flower(module, at, size, up=V((0, 1, 0)), tint=None, cup=.25, both=False, back=False):
    """Five petals round a pale heart, one sheet each. back: five more on the other side, for a material that hides back faces.
    both never had an effect (its petals lay on the corners of the first ones and were dropped); it stays for the old calls."""
    up = V(up).normalized()
    x = up.cross(V((0, 0, 1)) if abs(up.z) < .9 else V((1, 0, 0))).normalized()
    z = up.cross(x)
    at, tint, spin = V(at), tint or random.choice(PINK), random.uniform(0, 2 * pi)
    points, faces, colors = [at], [], []
    for k in range(5):
        a = spin + k * 2 * pi / 5
        out = lambda t, r, lift: at + (x * cos(a + t) + z * sin(a + t)) * size * r + up * size * lift
        n = len(points)
        points += [out(-.46, .72, cup * .6), out(0, 1, cup), out(.46, .72, cup * .6)]
        faces.append([0, n, n + 1, n + 2]); colors.append([tint.lerp(PINK[2], .5), tint, tint.lerp(WHITE, .28), tint])
    module.add(points, faces, colors)
    if back:
        module.add(points, [f[::-1] for f in faces], [tint * .85] * 5)

def wall(module, a, b, tall, deep=.75, tints=ROCK, course=.46, broken=.55, long=(.55, 1.05), **kw):
    """A run of rough courses; tall is a height or a function of 0-1 along it. The top is ragged."""
    a, b = V(a), V(b)
    length = (b - a).length
    d = (b - a) / length
    yaw = degrees(math.atan2(d.x, d.z)) + 90
    for level in range(24):
        y0, at, placed = level * course, random.uniform(-.35, 0), False
        while at < length:
            wide = random.uniform(*long)
            t = (at + wide / 2) / length
            top = tall(max(0, min(1, t))) if callable(tall) else tall
            if 0 <= t <= 1 and y0 + course * random.uniform(.3, .3 + broken) < top:
                p = a + d * (at + wide / 2)
                stone(module, (p.x, min(a.y, b.y) + y0 + course / 2, p.z), (wide * .97, course * random.uniform(.94, 1.04), deep * random.uniform(.88, 1.08)), yaw + random.uniform(-2.5, 2.5),
                      rough=.05, chips=random.choice((1, 2, 2, 3)), tint=random.choice(tints), moss=.28 if level == 0 else .14, **kw)
                placed = True
            at += wide
        if not placed:
            return

def pole(module, a, b, r, tint=None, n=7):
    tube(module, a, b, r, r * .88, tint or random.choice(TIMBER), n=n, bevel=.008, ao=.12, jitter=.08)

def lashing(module, at, axis, r, turns=4):
    at, axis = V(at), V(axis).normalized()
    for k in range(turns):
        c = at + axis * (k - (turns - 1) / 2) * .045
        tube(module, c - axis * .021, c + axis * .021, r, r, ROPE * random.uniform(.82, 1.05), n=8, bevel=.006, ao=0)

def loft(sections, tint, module):
    """A skin over a row of loops, seen from both sides: two sheets a little apart, for Blender drops a second face on the same corners."""
    points, faces, colors, n = [V(p) for loop in sections for p in loop], [], [], len(sections[0])
    lean = [V((0, 0, 0)) for _ in points]
    for a in range(len(sections) - 1):
        for i in range(n - 1):
            p, q, r, s = a * n + i, a * n + i + 1, (a + 1) * n + i + 1, (a + 1) * n + i
            shade = tint * random.uniform(.9, 1.06)
            for f in ([p, q, r], [p, r, s]):                             # both sheets fold along the same line, or one would show through the other
                faces.append(f); colors.append(shade)
                for k in f:
                    lean[k] += (points[f[1]] - points[f[0]]).cross(points[f[2]] - points[f[0]])
    module.add(points, faces, colors)
    module.add([p - (d.normalized() if d.length > 1e-6 else d) * .006 for p, d in zip(points, lean)], [f[::-1] for f in faces], colors)

def leaf(module, at, u, w, size, slim, tint, back=False):
    """One four-cornered leaf in the plane of u and w, one sheet. back: a second one on its other side, for a material that hides back faces."""
    turn = random.uniform(0, 2 * pi)
    points = [at + (u * cos(turn + k * pi / 2) + w * sin(turn + k * pi / 2)) * size * (1 if k % 2 else slim) for k in range(4)]
    module.add(points, [[0, 1, 2, 3]], [tint])
    if back:
        module.add(points, [[3, 2, 1, 0]], [tint])

def preview(folder, solids, water, shots):
    """Renders the scene from the game's camera height; shots are (name, x, z, pitch, distance)."""
    scene = bpy.context.scene
    for m in (*solids, water):
        m.use_nodes = True
        nt = m.node_tree
        nt.nodes.clear()
        attr, bsdf, end = nt.nodes.new("ShaderNodeVertexColor"), nt.nodes.new("ShaderNodeBsdfDiffuse"), nt.nodes.new("ShaderNodeOutputMaterial")
        attr.layer_name = "Shade"
        if m is water:
            split, ramp = nt.nodes.new("ShaderNodeSeparateColor"), nt.nodes.new("ShaderNodeValToRGB")
            ramp.color_ramp.elements[0].color, ramp.color_ramp.elements[1].color = (*lin("1f8c93"), 1), (1, 1, 1, 1)
            ramp.color_ramp.elements[1].position = .9
            nt.links.new(attr.outputs[0], split.inputs[0]); nt.links.new(split.outputs[0], ramp.inputs[0]); nt.links.new(ramp.outputs[0], bsdf.inputs[0])
        else:
            nt.links.new(attr.outputs[0], bsdf.inputs[0])
        nt.links.new(bsdf.outputs[0], end.inputs[0])
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
    sun.data.energy, sun.data.color = 3.6, (1, .93, .82)
    sun.rotation_euler = (radians(42), radians(12), radians(28))
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    cam.data.sensor_fit, cam.data.angle, cam.data.clip_end = "VERTICAL", radians(40), 400
    for o in (sun, cam):
        scene.collection.objects.link(o)
    scene.camera = cam
    scene.world = bpy.data.worlds.new("World")
    scene.world.use_nodes = True
    scene.world.node_tree.nodes["Background"].inputs[0].default_value = (.45, .66, .88, 1)
    scene.world.node_tree.nodes["Background"].inputs[1].default_value = .75
    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.view_settings.view_transform = "Standard"
    scene.render.resolution_x, scene.render.resolution_y = 1280, 720
    for name, x, z, pitch, back in shots:
        a = radians(pitch)
        cam.location = V((-x, -z, .9)) + V((0, cos(a), sin(a))) * back
        cam.rotation_euler = (radians(90) - a, 0, pi)
        scene.render.filepath = str(folder / f"{name}.png")
        bpy.ops.render.render(write_still=True)

def set_out(objects, placed):
    """Puts single pieces where the game will, for the .blend; placed as in placement.json."""
    swap, used = Matrix(((-1, 0, 0), (0, 0, -1), (0, 1, 0))), set()   # the game's axes to Blender's
    for p in placed:
        o = objects[p["kind"]]
        if p["kind"] in used:
            o = o.copy()
            bpy.context.scene.collection.objects.link(o)
        used.add(p["kind"])
        turn = Matrix.Rotation(radians(p["yaw"]), 3, "Y") @ Matrix.Rotation(radians(p["pitch"]), 3, "X") @ Matrix.Rotation(radians(p["roll"]), 3, "Z")
        o.location = swap @ V((p["x"], p["y"], p["z"]))
        o.rotation_mode = "QUATERNION"
        o.rotation_quaternion = (swap @ turn @ swap.inverted()).to_quaternion()
        o.scale = (p["scale"],) * 3

def export(folder, modules):
    """Builds each module and writes it as its own FBX, one unit to a metre, facing the game's way."""
    objects = {m.name: m.build() for m in modules}
    folder.mkdir(exist_ok=True)
    for name, o in objects.items():
        bpy.ops.object.select_all(action="DESELECT")
        o.select_set(True)
        bpy.context.view_layer.objects.active = o
        bpy.ops.export_scene.fbx(filepath=str(folder / f"{name}.fbx"), use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
                                 apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True, colors_type="LINEAR", mesh_smooth_type="FACE", bake_anim=False)
    return objects

def digest(modules):
    """A fingerprint of the geometry and paint, to tell a refactor from a change of shape."""
    import hashlib
    h = hashlib.sha1()
    for m in modules:
        h.update(repr((m.name, [tuple(round(c, 4) for c in v) for v in m.verts], m.faces, [tuple(round(x, 4) for x in c) for c in m.colors])).encode())
    return h.hexdigest()[:12]
