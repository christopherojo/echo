"""
Puts a land's loose pieces where the game has them, for pictures of it (TravelCard, StoryPages): in the .blend they lie round the
origin. The ferry with its rails, ramps, loads and lamp (FenFerrySceneBuilder.cs), and the Last Span's two rope bridges and the great
cable (LastSpanSceneBuilder.cs, LastSpanLand/FBX/places.json).

  put(objects, "FenFerry", x=0., down="west")     objects: those of the land. -> the new ones; what they were copied from is hidden

Places are the game's own: x east, y up, z north.
"""
import json
from math import atan2, cos, degrees, pi, radians, sin
from pathlib import Path

import bpy
from mathutils import Vector as V

HERE = Path(__file__).resolve().parent
DECK, LAMP, RAMP_UP = 1.6, (0., 5.65, -1.35), 80.
HALF_X, HALF_Z, CUT, RAMP, IN = 14., 10.5, 4.5, 5., .22     # as in FenFerry/build.py and FerryDeck.cs
LOADS = (-8, 5.5), (0, 7.4), (8, 5.5), (8, -5.5), (0, -7.4), (-8, -5.5)


def at(x, y, z):
    return V((-x, -z, y))


def _lin(c):
    v = [int(c[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in v)


class _Pieces:
    def __init__(self, objects):
        self.of = {o.name.split(".")[0]: o for o in objects if o.type == "MESH"}
        self.made, self.used = [], set()

    def lay(self, name, place, yaw=0., turn=None):
        o = self.of[name].copy()
        self.used.add(name)
        bpy.context.scene.collection.objects.link(o)
        o.hide_render = o.hide_viewport = False
        o.rotation_mode, o.scale = "XYZ", (1, 1, 1)
        o.location, o.rotation_euler = at(*place), turn or (0, 0, -radians(yaw))
        self.made.append(o)
        return o

    def rope(self, like, points, r, colour, name="Rope"):
        """A rope through places of the game, painted like the piece `like`."""
        p = [at(*q) for q in points]
        verts, faces, n = [], [], 6
        for i, q in enumerate(p):
            way = (p[min(i + 1, len(p) - 1)] - p[max(i - 1, 0)]).normalized()
            a = way.cross(V((0, 0, 1)) if abs(way.z) < .9 else V((1, 0, 0))).normalized()
            b = way.cross(a)
            verts += [q + (a * cos(2 * pi * k / n) + b * sin(2 * pi * k / n)) * r for k in range(n)]
        for i in range(len(p) - 1):
            faces += [(i * n + k, i * n + (k + 1) % n, (i + 1) * n + (k + 1) % n, (i + 1) * n + k) for k in range(n)]
        data = bpy.data.meshes.new("Rope")
        data.from_pydata([tuple(v) for v in verts], [], faces)
        paint = data.color_attributes.new("Shade", "FLOAT_COLOR", "POINT")
        c = _lin(colour)
        for i, e in enumerate(paint.data):
            k = .82 + .3 * ((i // n) % 2)                   # laid in strands
            e.color = (*(v * k for v in c), 1)
        data.materials.append(self.of[like].data.materials[0])
        o = bpy.data.objects.new(name, data)
        bpy.context.scene.collection.objects.link(o)
        self.made.append(o)
        return o

    def done(self, *more):
        for name in (*self.used, *more):
            if name in self.of:
                self.of[name].hide_render = True
        bpy.context.view_layer.update()
        return self.made


def _rails():
    c = [(-HALF_X, HALF_Z - CUT), (-HALF_X + CUT, HALF_Z), (HALF_X - CUT, HALF_Z), (HALF_X, HALF_Z - CUT), (HALF_X, -HALF_Z + CUT), (HALF_X - CUT, -HALF_Z), (-HALF_X + CUT, -HALF_Z), (-HALF_X, -HALF_Z + CUT)]
    for i, (a, b) in enumerate(zip(c, c[1:] + c[:1])):
        a, b = V((a[0], 0, a[1])), V((b[0], 0, b[1]))
        long = (b - a).length
        many = max(1, round(long / 4.75))
        cuts = [0, (long - RAMP) / 2, (long + RAMP) / 2, long] if i in (3, 7) else [long * k / many for k in range(many + 1)]
        for s, t in zip(cuts, cuts[1:]):
            yield i, a.lerp(b, s / long), a.lerp(b, t / long)


def _ferry(p, x=0., down="", loads=True, broken=()):
    """x: where the middle of the ferry is. down: which ramps lie on a landing, "west", "east" or both. broken: rails that are only stumps."""
    for name in ("FF_Ferry", "FF_FerryLight"):              # its wake's colours are orders to the game's shader: it stays away
        p.lay(name, (x, DECK, 0))
    for name in ("FF_Lamp", "FF_LampLight"):
        p.lay(name, (x + LAMP[0], DECK + LAMP[1], LAMP[2]))
    for k, (i, a, b) in enumerate(_rails()):
        long, side = (b - a).length, {3: "east", 7: "west"}.get(i)
        if side and abs(long - RAMP) < .1:
            up = 0. if side in down else radians(RAMP_UP)
            p.lay("FF_Ramp", (x + (HALF_X if side == "east" else -HALF_X), DECK, 0), turn=(0, up, 0 if side == "east" else pi))
            continue
        kind = "A" if abs(long - 4.75) < .1 else "B" if long > 5 else "C"
        out = V((a.z - b.z, 0, b.x - a.x)).normalized()
        m = (a + b) / 2 - out * IN
        p.lay(("FF_Stump" if k in broken else "FF_Rail") + kind, (x + m.x, DECK, m.z), degrees(atan2(-(b.z - a.z), b.x - a.x)))
    for k, (u, v) in enumerate(LOADS if loads else ()):
        p.lay("FF_LoadA" if k % 2 == 0 else "FF_LoadB", (x + u, DECK, v), k * 40)
        p.lay("FF_Lash", (x + u, DECK, v))
    return p.done("FF_Wake", "FF_Ramp", *(f"FF_{n}{k}" for n in ("Rail", "Stump") for k in "ABC"), "FF_LoadA", "FF_LoadB", "FF_Lash")


def _span(p, sag=.55, planks=22):
    places = json.loads((HERE / "LastSpanLand/FBX/places.json").read_text(encoding="utf-8"))
    for name in ("bridge", "cleft"):
        near, far, post = (V(places[name][k]) for k in ("near", "far", "post"))
        low = lambda t: -4 * sag * t * (1 - t)
        for i in range(planks):
            t = (i + .5) / planks
            q = near.lerp(far, t)
            p.lay("LS_Plank", (q.x, q.y + low(t), q.z))
        beyond = far.z + (near.z - post.z)
        for side in (-1, 1):
            x = near.x + side * abs(post.x - near.x)
            line = [(t, V((x if t in (0, 1) else near.x + side * 1.12, 0, post.z + (beyond - post.z) * t))) for t in [k / 14 for k in range(15)]]
            hand = [(q.x, post.y + (low(t) * 1.25), q.z) for t, q in line]
            p.rope("LS_Plank", hand, .055, "c9b48c")
            p.rope("LS_Plank", [(near.x + side * 1.06, near.y - .06 + low(k / 12), near.z + (far.z - near.z) * k / 12) for k in range(13)], .06, "a98e68")
            for k in range(1, 14, 2):
                t, q = line[k]
                p.rope("LS_Plank", [hand[k], (near.x + side * 1.08, near.y - .04 + low(min(max((q.z - near.z) / (far.z - near.z), 0), 1)), q.z)], .028, "c9b48c")
    a, b = ([V(e["at"]) for e in places["cable"][k]] for k in ("ends", "bollard"))
    for high, low_ in zip(a, b):                            # from the towers to the bollards, and once round each
        p.rope("LS_Plank", [tuple(high.lerp(low_, t) + V((0, -.5 * 4 * t * (1 - t), 0))) for t in [k / 10 for k in range(11)]], .13, "8f93a8", "Cable")
        p.rope("LS_Plank", [(low_.x + .46 * cos(w), low_.y - .30 - .05 * w, low_.z + .46 * sin(w)) for w in [k * .5 for k in range(26)]], .11, "8f93a8", "Cable")
    p.rope("LS_Plank", [tuple(b[0].lerp(b[1], t) + V((0, -.25 - .5 * 4 * t * (1 - t), 0))) for t in [k / 14 for k in range(15)]], .13, "8f93a8", "Cable")
    return p.done("LS_Plank")


def put(objects, land, **how):
    return {"FenFerry": _ferry, "LastSpan": _span}[land](_Pieces(objects), **how)
