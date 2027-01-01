"""The people on the stands of the Muster Ground: the folk of Highmarch as the Drum Captain remembers them. Figures of light, one mesh for all.

Each stands upright, faces the middle of the ground and lets its arms hang; everything it does is done by the shader (EchoCrowd.shader), which
reads who a point belongs to from the mesh:
  UV 0    x and z of the figure's feet (m)                 UV 1    how high they stand (m), and how big it is (share of a grown-up)
  UV 2    a number of its own (0 to 1); -1, 0 or 1 for the left arm, the body, the right arm (a flag belongs to the arm that holds it)
  Shade   red: how late it goes over to the players' side (0 to 1, evenly spread, neighbours alike); green: light and shade
posed() is the same movement in Python, only for looking at it here. Change both or none."""
import math
import random

import numpy as np
from mathutils import Vector as V, noise

SHOULDER = (.2, 1.3)                                                   # to the side, and up (m)

class Body:
    def __init__(self):
        self.points, self.faces, self.shades, self.arms = [], [], [], []

    def rings(self, rows, n, arm=0, spin=0.):
        """A skin through rings of (x, y, z, half width, half depth, shade); half widths of 0 close it."""
        first = len(self.points)
        for x, y, z, w, d, shade in rows:
            for i in range(n if w > 0 else 1):
                a = spin + 2 * math.pi * i / n
                self.points.append((x + math.sin(a) * w, y, z + math.cos(a) * d))
                self.shades.append(shade)
                self.arms.append(arm)
        at = first
        for lower, upper in zip(rows, rows[1:]):
            low, high = n if lower[3] > 0 else 1, n if upper[3] > 0 else 1
            for i in range(n):
                j = (i + 1) % n
                a, b, c, d = at + i % low, at + j % low, at + low + j % high, at + low + i % high
                face = [a, b, c, d] if low > 1 and high > 1 else [a, b, d] if low > 1 else [a, c, d]
                self.faces.append(face if upper[1] >= lower[1] else face[::-1])
            at += low

    def sheet(self, corners, shade, arm):
        for turn in (1, -1):
            first = len(self.points)
            self.points += corners
            self.shades += [shade] * 4
            self.arms += [arm] * 4
            self.faces.append([first + i for i in (0, 1, 2, 3)][::turn])

def figure(kind):
    """0 a hood, 1 a broad hat, 2 a fur cap, 3 bare headed with a plait, 4 a watchman's kettle hat; the feet at 0, looking along z."""
    b, coat = Body(), random.uniform(.42, .62)
    wide = random.uniform(.92, 1.16)
    b.rings([(0, 0, 0, .27 * wide, .23 * wide, coat * .55), (0, .5, 0, .235 * wide, .2 * wide, coat * .85), (0, 1.0, 0, .185 * wide, .15 * wide, coat),
             (0, 1.3, 0, .225 * wide, .145, coat * 1.3), (0, 1.44, .01, .085, .085, coat * 1.1)], 6, spin=math.pi / 6)
    if kind == 0:
        b.rings([(0, 1.38, .02, .15, .13, coat * 1.25), (0, 1.55, .0, .15, .155, coat * 1.4), (0, 1.72, -.04, .1, .11, coat * 1.55), (0, 1.82, -.12, 0, 0, coat * 1.6)], 6)
        b.rings([(0, 1.45, .08, .07, .07, .95), (0, 1.56, .09, .085, .085, 1.), (0, 1.66, .06, 0, 0, .9)], 5)
    else:
        b.rings([(0, 1.4, .01, .06, .06, .8), (0, 1.5, .02, .105, .105, .95), (0, 1.62, .015, .11, .115, 1.), (0, 1.72, 0, 0, 0, .8)], 6)
    if kind == 1:
        b.rings([(0, 1.6, 0, .27, .27, .5), (0, 1.66, 0, .13, .13, .75), (0, 1.8, -.01, 0, 0, .8)], 7)
    elif kind == 2:
        b.rings([(0, 1.58, 0, .145, .15, .45), (0, 1.7, 0, .155, .16, .5), (0, 1.79, 0, 0, 0, .65)], 7)
    elif kind == 3:
        b.rings([(0, 1.64, -.1, .06, .06, .4), (.0, 1.4, -.17, .045, .045, .38), (0, 1.12, -.17, 0, 0, .3)], 4)
    elif kind == 4:
        b.rings([(0, 1.61, 0, .21, .22, .6), (0, 1.65, 0, .13, .135, .85), (0, 1.79, 0, 0, 0, 1.)], 7)
    for side in (-1, 1):
        x, y = SHOULDER[0] * side * (.5 + .5 * wide), SHOULDER[1]
        b.rings([(x, y + .05, 0, 0, 0, coat * 1.35), (x, y - .03, 0, .066, .066, coat * 1.35), (x, y - .4, 0, .052, .052, coat * 1.15), (x, y - .43, 0, .045, .05, .95), (x, y - .57, 0, 0, 0, .95)], 4, side)
    if random.random() < .16:
        # A little flag on a stick, held in the right hand: it hangs down beside the leg until the arm goes up.
        x, y = SHOULDER[0], SHOULDER[1] - .5
        b.rings([(x, y + .12, .03, .014, .014, .5), (x, y - .62, .03, .014, .014, .5)], 3, 1)
        b.sheet([(x, y - .62, .03), (x, y - .3, .03), (x + .02, y - .36, .5), (x + .02, y - .56, .5)], random.choice((.95, .7)), 1)
    return b

class Crowd:
    """Takes places and builds the one mesh, as the modules of scenekit do."""
    def __init__(self, name, material):
        self.name, self.material, self.people = name, material, []

    def stand(self, x, y, z, size=None, kind=None):
        size = size or (random.uniform(.92, 1.08) if random.random() < .88 else random.uniform(.62, .72))
        self.people.append([V((x, y, z)), size, figure(random.choice((0, 0, 0, 1, 2, 2, 3, 3)) if kind is None else kind), random.random()])

    def settle(self):
        """Who goes over to the players first: whole groups of neighbours, and evenly many at any time."""
        likes = [noise.noise(V((p.x * .13, 3.3, p.z * .13))) + .35 * noise.noise(V((p.x * .6, 7, p.z * .6))) for p, _, _, _ in self.people]
        order = np.argsort(np.argsort(likes))
        self.late = (order + .5) / len(likes)

    def tris(self):
        return sum(len(f) - 2 for _, _, b, _ in self.people for f in b.faces)

    def build(self, pose=None):
        """pose: what posed() takes, only for pictures."""
        import bpy
        self.settle()
        verts, faces, corners = [], [], []
        for (foot, size, body, seed), late in zip(self.people, self.late):
            first = len(verts)
            ahead = V((-foot.x, 0, -foot.z)).normalized()
            right = V((ahead.z, 0, -ahead.x))
            for p, arm in zip(body.points, body.arms):
                q = posed(p, arm, seed, late, foot, pose) if pose else p
                w = foot + (right * q[0] + V((0, q[1], 0)) + ahead * q[2]) * size
                verts.append((-w.x, -w.z, w.y))
            for f in body.faces:
                f = f[::-1]
                faces.append([first + i for i in f])
                corners += [((foot.x, foot.z), (foot.y, size), (seed, body.arms[i]), (late, body.shades[i], 0, 1)) for i in f]
        me = bpy.data.meshes.new(self.name)
        me.from_pydata(verts, [], faces)
        me.materials.append(self.material)
        me.color_attributes.new("Shade", "FLOAT_COLOR", "CORNER")
        for k in range(3):
            me.uv_layers.new(name=f"UV{k}")
        shade, layers = me.color_attributes["Shade"], [me.uv_layers[f"UV{k}"] for k in range(3)]
        for i, corner in enumerate(corners):
            shade.data[i].color = corner[3]
            for k in range(3):
                layers[k].data[i].uv = corner[k]
        me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
        o = bpy.data.objects.new(self.name, me)
        bpy.context.scene.collection.objects.link(o)
        return o

# ---- the shader's movement, for pictures ------------------------------------------------------------------------------------------

def smooth(a, b, x):
    t = min(1, max(0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)
mix = lambda a, b, t: a + (b - a) * t
fract = lambda x: x - math.floor(x)

def posed(p, arm, seed, late, foot, s):
    """s: beat, support, hers and theirs (clap, hop, arms, gasp), sway, stamp, bow, sit, wave and throw (where, half width, strength), swing."""
    two, three = fract(seed * 61.7), fract(seed * 313.3)
    camp = smooth(late - .03, late + .03, s["support"] * 1.06 - .03)
    clap, hop, arms, gasp = (smooth(seed * .85, seed * .85 + .15, mix(a, b, camp)) for a, b in zip(s["hers"], s["theirs"]))
    ring = fract(math.atan2(foot.x, foot.z) / (2 * math.pi))
    def crest(at, half, strong):
        d = abs(fract(ring - at + .5) - .5)
        return strong * smooth(half, half * .35, d)
    wave, throw = crest(*s["wave"]), crest(*s["throw"]) * (1 if two < .6 else 0)
    beat = s["beat"] + (two - .5) * .12
    apart = abs(math.sin(math.pi * beat))
    x, y, z = p
    if arm:
        ahead, out, long = .18 + .12 * two, .1, 1.
        ahead, out = mix(ahead, 1.3, clap), mix(out, mix(-.4, .42, apart), clap)
        ahead, out, long = mix(ahead, 2.45, gasp), mix(out, -.2, gasp), mix(long, .62, gasp)
        up = max(arms, wave)
        ahead, out, long = mix(ahead, 2.75 + .2 * three, up), mix(out, .3 + .22 * math.sin(math.pi * beat + 6 * two), up), mix(long, 1, up)
        if arm > 0:
            ahead, out = mix(ahead, mix(3.7, .9, s["swing"]), throw), mix(out, .1, throw)
        down, across, thick = SHOULDER[1] - y, x - SHOULDER[0] * arm, z
        x = SHOULDER[0] * arm + across * math.cos(out) + arm * math.sin(out) * down * long
        y = SHOULDER[1] - math.cos(ahead) * math.cos(out) * down * long + thick * math.sin(ahead)
        z = math.sin(ahead) * math.cos(out) * down * long + thick * math.cos(ahead)
    y *= mix(1, .7, s["sit"] * (1 - max(hop, arms, wave)))
    if s["bow"] > 0:
        turn = 1.0 * s["bow"] * smooth(.6, 1., y) * (1 if two < .6 else .25)
        down, z0 = y - .8, z
        if y > .6:
            y, z = .8 + down * math.cos(turn) - z0 * math.sin(turn), z0 * math.cos(turn) + down * math.sin(turn)
    z -= .16 * gasp * y
    x += y * (.13 * s["sway"] * math.sin(math.pi * .5 * beat) + .1 * s["stamp"] * math.sin(math.pi * beat))
    y += (hop * (.1 + .2 * two) + .06 * s["stamp"]) * apart + .22 * wave
    return x, y, z

REST = dict(beat=0., support=0., hers=(0, 0, 0, 0), theirs=(0, 0, 0, 0), sway=0., stamp=0., bow=0., sit=0., wave=(0, .1, 0), throw=(0, .1, 0), swing=0.)
