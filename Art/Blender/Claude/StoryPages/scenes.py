"""
What every panel is drawn with, for use inside Blender: a Board is a panel whose layers are taken from a Stage by one camera, first the
land with everybody's shadows, then the figures cut out by it. `draw.py` runs them.
"""
import numpy as np

import inkkit as ink
from boards import BOARDS
from book import Panel
from drawing import finish
from inkkit import F
from stagekit import V, Figure, Stage, game, look, radians  # noqa: F401
from math import atan, degrees, tan

BOOK = {}


def scene(stage, name, land=None):
    """land: a key of LANDS. Panels on the same land are drawn one after the other without opening it again."""
    def keep(make):
        BOOK[stage, name] = land, make
        return make
    return keep


def absent(figures):
    """As if they were not there. -> brings them back"""
    seen = [(o, o.hide_render) for f in figures for o in (f.objects if hasattr(f, "objects") else [f])]
    for o, _ in seen:
        o.hide_render = True

    def back():
        for o, was in seen:
            o.hide_render = was
    return back


class Board(Panel):
    def __init__(self, stage, name):
        how = next(h for page in BOARDS[stage] for n, h in page if n == name)
        super().__init__(name, **how)

    def eye(self, s, at, to, fov=40., roll=0.):
        """fov across the finished panel; the picture is taken wider, by the rim that every layer has."""
        self.s = s
        s.eye(at, to, degrees(2 * atan(tan(radians(fov / 2)) * self.rest)), roll)
        return self

    def on(self, p):
        """Where a point of the world, or of the finished panel (two shares), lies in a layer."""
        if len(p) == 2:
            return (p[0] - .5) / self.rest + .5, (p[1] - .5) / self.rest + .5
        x, y, _ = self.s.on_screen(p)
        return x, y

    # -- layers
    def back(self, figures=(), after=None, come=(0, 0, 1.05), sky=None, when=None, without=(), **how):
        """The land without the figures, but with their shadows. figures: everybody who stands in it. sky: a painting behind it, where the land has none. without: who may be away, and throws no shadow (shade)."""
        there = absent(without)
        shot = self.s.shoot(self.w, self.h, behind=figures)
        there()
        a = finish(shot, **self.finely({"bg": None if sky is not None else "000000", "brush": 3.2, "outer": 1.1, "inner": .6, "far": 45, "haze": getattr(self.s, "haze", None), **how}))
        if sky is not None:
            a = ink.over(sky, a)
        self.put(after(a) if after else a, come, when=when)
        return self

    def shade(self, figures, others=(), come=(0, 0, 1.05), only=0):
        """The shadow of figures that are not always there, as a layer on the land that `back` drew with others only."""
        flat = lambda shot: finish(shot, bg="808080", brush=0, outer=0, inner=0)[..., :3].mean(2)
        dark = flat(self.s.shoot(self.w, self.h, behind=[*others, *figures]))
        back = absent(figures)
        bare = flat(self.s.shoot(self.w, self.h, behind=others))
        back()
        a = np.clip((bare - dark) / np.maximum(bare - .08, .05), 0, 1)
        self.put(np.dstack([np.ones(a.shape + (3,), F) * ink.rgb("241638"), np.where(a > .06, a * .85, 0)]).astype(F), come, only=only)
        return self

    def finely(self, how):
        """Ink and brush are as broad on a large picture as on a small one."""
        return {k: v * self.fine if k in ("outer", "inner", "brush") else v for k, v in how.items()}

    def people(self, figures, after=None, come=(0, 0, 1.), land=True, when=None, alpha=(1, 1), dye=True, end=(0, 0, 1.), only=0, **how):
        """Figures and things as a layer of their own. land: what stands before them hides them. dye: your cloaks take the players' own colours. only: as in put."""
        walls = [o for o in self.s.land if not o.hide_render and o.type == "MESH"] if land else []
        how = self.finely({"outer": 1.7, "inner": .85, **how})
        shot = self.s.shoot(self.w, self.h, only=figures, holdout=walls)
        a = finish(shot, **how)
        if after:
            a = np.dstack([after(a[..., :3]), a[..., 3]])
        self.put(a, come, when=when, alpha=alpha, end=end, only=only)
        for f in [f for f in figures if dye and getattr(f, "dye", 0)]:
            back = white(f)
            shot = self.s.shoot(self.w, self.h, only=[f], holdout=walls + [g for g in figures if g is not f])
            back()
            a = finish(shot, **how)
            cloth = ink.resize(np.ascontiguousarray(shot.rgba[..., 3]), self.w, self.h, "triangle")
            if cloth.max() > .02:
                self.put(np.dstack([after(a[..., :3]) if after else a[..., :3], np.clip(cloth, 0, 1)]), come, when=when, alpha=alpha, dye=f.dye, end=end, only=only)
        return self

    def glow(self, colour, *spots, alpha=(1, 1), when=None, come=(0, 0, 1.), dye=0, only=0):
        """Soft lights on top. spots: place (three numbers in the world or two shares of the panel), radius (share of the width), strength. dye: as in put."""
        self.put(ink.light(self.w // 2, self.h // 2, colour, [(*self.on(p), r / self.rest, k) for p, r, k in spots]), come, add=True, alpha=alpha, when=when, dye=dye, only=only)
        return self

    def drift(self, kind, count, colour, size=.012, seed=0, come=(.05, -.05, 1.12), add=False, **how):
        self.put(ink.bits(self.w, self.h, kind, count, colour, size, seed, **how), come, add=add)
        return self

    def trail(self, points, colour="ffd27a", width=.006, steps=1, when=(0, 1), strength=1., comet=True):
        """A line of light through points (world or panel), in as many layers as it takes to see it grow."""
        p = np.array([self.on(q) for q in points]) * (self.w, self.h)
        far = np.r_[0, np.cumsum(np.hypot(*np.diff(p, axis=0).T))]
        n = max(60, int(far[-1] / 2.5))
        t = np.linspace(0, far[-1], n)
        line = np.c_[np.interp(t, far, p[:, 0]), np.interp(t, far, p[:, 1])]
        yy, xx = np.mgrid[0:self.h, 0:self.w].astype(F)
        for k in range(steps):
            a, white = np.zeros((self.h, self.w), F), np.zeros((self.h, self.w), F)
            for i in range(n * k // steps, n * (k + 1) // steps):
                u = i / n
                s = width * self.w * ((.35 + .65 * u) if comet else 1.)
                R = int(s * 6) + 2
                x, y = line[i]
                box = np.s_[max(0, int(y) - R):max(0, int(y) + R), max(0, int(x) - R):max(0, int(x) + R)]
                d = ((xx[box] - x) ** 2 + (yy[box] - y) ** 2) / (s * s)
                a[box] = np.maximum(a[box], np.exp(-d * .30) * .45 + np.exp(-d * 2) * .7)
                white[box] = np.maximum(white[box], np.exp(-d * 2.6))
            c = ink.rgb(colour) + (1 - ink.rgb(colour)) * np.clip(white, 0, 1)[..., None] * .85
            w = when[1] - when[0]
            self.put(np.dstack([c, np.clip(a * strength, 0, 1)]), add=True, when=None if steps == 1 and when == (0, 1) else (when[0] + w * k / steps, when[0] + w * (k + 1) / steps))
        return self

    def painting(self, a, **how):
        """Something painted by hand of numbers over the whole layer."""
        self.put(a, **how)
        return self


# ---- the lands ----------------------------------------------------------------------------------------------------------
# file and how it is painted; loose: pieces that the game puts in place itself (loosekit.put); haze, sun (strength, colour) and air as in the pictures between the stages.
LANDS = {
    "Roof": dict(file="StoryPages/Figures/Roof.blend"),
    "Room": dict(file="StoryPages/Figures/Room.blend"),
    "Coast": dict(file="SaltcoastLand/SaltcoastLand.blend", paint=dict(water="4fa3c4", mirror=.35), haze=("dfe8f6", .7, 60, 320), sun=(3.5, "fff0d8"), air=("bcd0f2", .85)),
    "Front": dict(file="WarFront/WarFront.blend", paint=dict(water="4fa3c4", mirror=.35), haze=("dfe8f6", .7, 60, 300), sun=(3.5, "ffeccc"), air=("bcd0f2", .85)),
    "Early": dict(file="EarlyValley/EarlyValley.blend", paint=dict(water="5fb0c8"), haze=("dfe6f4", .7, 60, 300), sun=(3.4, "ffeccc"), air=("c0ccf0", .85)),
    "Waking": dict(file="AwakeningLand/AwakeningLand.blend", paint=dict(water="5fb0c8"), haze=("dcd2f2", .7, 40, 220), sun=(3.4, "ffeccc"), air=("c0ccf0", .85)),
    "Pans": dict(file="SaltPansLand/SaltPansLand.blend", paint=dict(water="cfd8f4", mirror=.75), haze=("eadcf0", .62, 60, 300), sun=(3.2, "fff0dc"), air=("c9c6f0", .8)),
    "Wood": dict(file="Greenwood/Greenwood.blend", paint=dict(water="5f9f9a"), haze=("dfe6c4", .75, 45, 110), sun=(3.6, "ffecb8"), air=("bfd2c0", .8)),
    "Grove": dict(file="Greenwood/GreenwoodUpper.blend", paint=dict(water="5f9f9a"), haze=("dfe6c4", .75, 45, 110), sun=(3.6, "ffecb8"), air=("bfd2c0", .8)),
    "March": dict(file="HighmarchLand/HighmarchLand.blend", paint=dict(water="8fb8dc"), haze=("ead9ea", .6, 70, 330), sun=(3.2, "ffe2c4"), air=("b4c0ee", .85)),
    "Muster": dict(file="MusterGroundLand/MusterGroundLand.blend", paint=dict(water="8fb8dc"), haze=("d5dcf0", .6, 70, 330), sun=(3.2, "ffe2c4"), air=("b4c0ee", .85)),
    "Pass": dict(file="BuriedPassLand/BuriedPassLand.blend", paint=dict(water="8fa8dc"), haze=("cdc6ea", .62, 60, 280), sun=(2.8, "ffe4dc"), air=("a9aee6", .85)),
    "Forge": dict(file="AshforgeLand/AshforgeLand.blend", paint=dict(water="6fa8b0"), haze=("f2d6cc", .8, 48, 170), sun=(3.3, "ffdcb0"), air=("d6b8d2", .75)),
    "Span": dict(file="LastSpanLand/LastSpanLand.blend", loose=dict(land="LastSpan"), paint=dict(water="6fa8b0"), haze=("dcc8c4", .6, 60, 300), sun=(3.2, "ffd8a8"), air=("c8b4d8", .85)),
    "Fen": dict(file="FenlightLand/FenlightLand.blend", paint=dict(water="6f86c8", mirror=.6), haze=("8f8cc4", .6, 60, 300), sun=(2.8, "ffc08c"), air=("9a9ee0", 1.)),
    # The ferry waiting at the landing, under way, and where it lands at last.
    **{name: dict(file="FenFerry/FenFerry.blend", loose=dict(land="FenFerry", **how), paint=dict(water="6f86c8", mirror=.6), haze=("8f8cc4", .6, 60, 300), sun=(2.8, "ffc08c"), air=("9a9ee0", 1.))
       for name, how in dict(Ferry=dict(down="west"), Crossing=dict(x=26.), Landed=dict(x=60., down="east")).items()},
    "Valley": dict(file="LostValleyLand/LostValleyLand.blend", paint=dict(water="6f9fc8"), haze=("e6d2ee", .5, 70, 330), sun=(3.6, "ffe2c0"), air=("c4b8ec", .8)),
    "Capital": dict(file="OldCapitalLand/OldCapitalLand.blend", paint=dict(water="7a68b8", mirror=.8), haze=("b49ad6", .5, 70, 300), sun=(3., "fff0dc"), air=("b3a2ea", .8)),
}


def opened(land):
    how = LANDS.get(land, {})
    s = Stage(how.get("file"), **how.get("paint", {}))
    s.haze = how.get("haze")
    if "loose" in how:
        import loosekit
        s.land += loosekit.put(s.land, **how["loose"])
    if land == "Capital":
        settle(s)
    if land == "Forge":                                     # parts that the game puts in place itself lie round the origin
        for o in s.land:
            if o.type == "MESH" and max((o.matrix_world @ V(c)).xy.length for c in o.bound_box) < 13 and "_Land" not in o.name and "_Cliff" not in o.name:
                o.hide_render = True
    return s


def settle(s):
    """The Old Capital's loose parts at their places in the game; its night side, which only the lake shows, hidden."""
    import json
    from stagekit import CLAUDE, bpy
    places = json.loads((CLAUDE / "OldCapitalLand/FBX/places.json").read_text(encoding="utf-8"))["pieces"]
    for o in list(s.land):
        if o.name.startswith(("OC_Night", "OC_WaterIsle", "OC_Hawser", "OC_Rail", "OC_Boards", "OC_IsleFloor", "OC_PanFloor", "OC_KnotHeart", "OC_Strand")):
            o.hide_render = True
        for k, spot in enumerate(places.get(o.name, [])):
            q = o if k == 0 else o.copy()
            if k:
                bpy.context.scene.collection.objects.link(q)
                s.land.append(q)
            x, y, z = spot["at"]
            q.location, q.rotation_mode, q.rotation_euler = (-x, -z, y), "XYZ", (0, 0, -radians(spot["yaw"]))


def lit(s, land, side=50, high=42, strength=1., air=1.):
    """The land's own sun and sky, seen from where the camera is."""
    how = LANDS[land]
    s.sun(how["sun"][0] * strength, how["sun"][1], side, high)
    s.air(how["air"][0], how["air"][1] * air)
    return s


# ---- who comes again and again ------------------------------------------------------------------------------------------
AMBER, TEAL, GOLD, VIOLET = "ffb648", "58e0ea", "ffd27a", "b98cff"


CLOAKS = "f7af6b", "72d3e2"                                 # as in book.py: what the first and the second wear until they choose
# Hood, cowl, cape and cloak are pieces of their own in the guard's model: how wide, from and to which height (as in InterfaceKit/cloak.py).
CLOTH = (.54, .43, 1.35), (.40, 1.37, 1.74), (.42, 1.23, 1.42), (.38, 1.27, 1.45), (.28, 1.35, 1.47), (.66, 1.15, 1.38)
_cloth = []


def cloth_of(o):
    """Which faces of the guard's body are the cloth in his own colour."""
    if not _cloth:
        at = [o.matrix_world @ v.co for v in o.data.vertices]
        root = list(range(len(at)))

        def find(i):
            while root[i] != i:
                root[i] = root[root[i]]
                i = root[i]
            return i
        for e in o.data.edges:
            root[find(e.vertices[0])] = find(e.vertices[1])
        pieces = {}
        for i in range(len(at)):
            pieces.setdefault(find(i), []).append(i)
        mine = set()
        for wide, low, high in CLOTH:
            found = [p for p in pieces.values() if len(p) > 200 and abs(max(at[i].x for i in p) - min(at[i].x for i in p) - wide) < .02
                     and abs(min(at[i].z for i in p) - low) < .012 and abs(max(at[i].z for i in p) - high) < .012]
            assert len(found) == 1, (wide, len(found))
            mine |= set(found[0])
        _cloth.extend(f.index for f in o.data.polygons if f.vertices[0] in mine)
    return _cloth


def guard(s, second=False, sword=True, **paint):
    """One of you two, in a cloak of their own colour: amber the first, teal the second, until the players choose others (Board.people)."""
    from stagekit import lin
    g = s.cast("Guard", **paint)
    body = next(o for o in g.meshes if o.name.startswith("EchoGuard"))
    slot = next(i for i, m in enumerate(body.data.materials) if "painted" in m.name)
    cloth = body.data.materials[slot].copy()
    cloth.name = "EG_cloth"
    body.data.materials.append(cloth)
    for i in cloth_of(body):
        body.data.polygons[i].material_index = len(body.data.materials) - 1
    if not paint.get("ghost"):
        g.paint(tint=(CLOAKS[second], 1., "MULTIPLY"), only=("cloth",))
        g.dye = 2 if second else 1
    if second:
        g.paint(only=("echo", "light", "glow"), flat=lin(TEAL))
    if not sword:
        g.hide("Greatsword")
    return g


def white(g):
    """Only the cloth and the light of a guard, both without a colour, everything else a hole. -> puts it back"""
    from stagekit import bpy, toon
    was = [(o, i, m) for o in g.meshes for i, m in enumerate(o.data.materials) if m]
    hole = bpy.data.materials.new("Hole")
    hole.use_nodes = True
    nt = hole.node_tree
    nt.nodes.clear()
    nt.links.new(nt.nodes.new("ShaderNodeHoldout").outputs[0], nt.nodes.new("ShaderNodeOutputMaterial").inputs[0])
    for o, i, m in was:
        if "cloth" in m.name:
            o.data.materials[i] = toon(m.copy(), g.how)
        elif "echo" in m.name and m.get("lit"):
            o.data.materials[i] = toon(m.copy(), g.how, (1, 1, 1), glow=1.6)
        else:
            o.data.materials[i] = hole

    def back():
        for o, i, m in was:
            o.data.materials[i] = m
    return back


def slung(s, g):
    """The sword on the back of somebody who needs both hands; to be called when he stands as he should."""
    g.hide("Greatsword")
    w = s.cast("Sword")
    g.carry(w, "spine_03", (.20, -.205, 1.50), (0, 203, 0))
    g.objects = [*g.objects, *w.objects]
    g.meshes = [*g.meshes, *w.meshes]
    return g


# The kite maker's parts by their size in the model (corners, top): what is coat, cape and skin.
COAT = {(252, 1.38): "coat", (120, .96): "coat", (140, 1.44): "cape", (84, 1.44): "cape", (216, 1.71): "skin", (36, 1.51): "skin", (16, 1.59): "skin"}
_coat = {}


def lost(s, clip="KiteMaker_Stand", share=.5, **paint):
    """
    The one everybody grieves for: always this red coat, black curls and, once he stands as he should, his face (`faced`).
    In the valley of today both have faded away, as from everybody there; the pages show what was.
    """
    from stagekit import lin
    f = s.cast("Kite").clip(clip, share=share).hide("KiteMaker_Light")
    body = next(o for o in f.meshes if o.name.startswith("KiteMaker_Body"))
    if not _coat:
        at, root = [o.z for o in (body.matrix_world @ v.co for v in body.data.vertices)], list(range(len(body.data.vertices)))

        def find(i):
            while root[i] != i:
                root[i] = root[root[i]]
                i = root[i]
            return i
        for e in body.data.edges:
            root[find(e.vertices[0])] = find(e.vertices[1])
        pieces = {}
        for i in range(len(at)):
            pieces.setdefault(find(i), []).append(i)
        part = {i: name for p in pieces.values() for (count, top), name in COAT.items() if len(p) == count and abs(max(at[i] for i in p) - top) < .008 for i in p}
        _coat.update({g.index: part[g.vertices[0]] for g in body.data.polygons if g.vertices[0] in part})
    slots = {}
    for name, colour in (("coat", "d8483f"), ("cape", "f0705c"), ("skin", "e6ae88")):
        m = body.data.materials[0].copy()
        m.name, m["flat"] = f"KM_{name}", lin(colour)
        body.data.materials.append(m)
        slots[name] = len(body.data.materials) - 1
    for i, name in _coat.items():
        body.data.polygons[i].material_index = slots[name]
    return f.paint(**paint)


def faced(s, f, mood="glad"):
    """The lost one's face as it is drawn: eyes, brows and a mouth. To be called when he stands as he should."""
    from plants import ball
    dark, before = "2a1820", len(s.mine)
    y = .088
    for k in (-1, 1):
        ball(s, (.034 * k, y, 1.608), (.0105, .009, .0155 if mood != "calm" else .0095), dark)
        ball(s, (.034 * k + .004, y + .009, 1.615), (.0042, .004, .0050), "ffffff", glow=1.)
        up = dict(glad=(.013, .004), fear=(.020, -.004), calm=(.006, .000))[mood]
        stick(s, [V((.014 * k, y + .008, 1.640 + up[0])), V((.034 * k, y + .006, 1.647 + sum(up) / 2)), V((.056 * k, y - .010, 1.638 + up[1]))], .0052, dark, r1=.0034)
    smile = dict(glad=.014, calm=.005, fear=-.006)[mood]
    if mood == "fear":
        ball(s, (0, y + .004, 1.525), (.013, .008, .017), "5a1f24")
    else:
        stick(s, [V((x, y + .006 - 6 * x * x, 1.530 + smile * ((x / .030) ** 2 - .5))) for x in (-.030, -.018, 0, .018, .030)], .0046, "7a2c30", r1=.0040)
    made = s.mine[before:]
    m = f.matrix("head") @ f.rig.data.bones["head"].matrix_local.inverted()
    for o in made:
        o.matrix_world = m @ o.matrix_world
        o.visible_shadow = False
    from stagekit import bpy
    bpy.context.view_layer.update()
    f.objects = [*f.objects, *made]
    return f


def king(s, crowned=True, age=5, **paint):
    """age: 1 young, 2 a man, 3 going grey, 4 nearly white, 5 the old king of every other page."""
    name = "King" if age == 5 else f"King{age}"
    k = s.cast(name, **paint).clip("Idle").show(*(f"{name}_{part}" for part in ("Body", "KindFace", "KindCloak")))
    return (k, crown(s, k)) if crowned else k


def hood(s, **paint):
    """The one nobody knows: all in black, so that nothing but the small lamp gives away whose hood it is."""
    h = s.cast("Hood", **paint).clip("Idle").show("Hood_Body", "Hood_KindCloak", "Hood_Up", "Hood_Lamp")
    return h.paint(tint=("35303c", .82), only=("painted", "breast"))


def friend(s, lantern=True, **paint):
    """The Lantern Keeper as you two know him: the broad hat, the gold light on his breast, and mostly the lantern on its pole."""
    k = s.cast("Keeper", **paint).clip("Idle")
    k.show("LK_Body", "LK_KindFace", "LK_KindCloak", "LK_SmallLamp", "LK_KindHat", "LK_KindLight", *(("LK_Pole", "LK_Lantern") if lantern else ()))
    if not lantern:                                         # the flame of the lantern on the pole is part of his light: it goes with the pole
        import bmesh
        for o in (o for o in k.meshes if o.name.startswith("LK_KindLight")):
            o.data, b = o.data.copy(), bmesh.new()
            b.from_mesh(o.data)
            gone = {i for i, m in enumerate(o.data.materials) if m and ("lamp_warm" in m.name or "flame" in m.name)}
            bmesh.ops.delete(b, geom=[f for f in b.faces if f.material_index in gone], context="FACES")
            b.to_mesh(o.data)
            b.free()
    return k


def crown(s, wearer=None, pieces=9, size=1., **paint):
    c = s.cast("Crown", **paint).show(*(f"Crown_{i + 1}" for i in range(pieces)))
    if wearer:
        put_on(wearer, c, size)
    return c


def put_on(wearer, c, size=1.):
    up = 1.905 if wearer.name.startswith("King") else {"Hood": 1.935}.get(wearer.name, 1.80)
    return wearer.carry(c, "Head", (0, -.012, up), (9, 0, 0), size * (1.18 if wearer.name == "Hood" else 1.))


def turned(thing, at, way, front=(0, -1, 0), size=1.):
    """Puts a thing somewhere in the world, its own z along `way` and its front (own -y) as near to `front` as goes."""
    from stagekit import Matrix, bpy
    z = V(way).normalized()
    y = -V(front)
    y = (y - z * y.dot(z)).normalized()
    root = thing.root if isinstance(thing, Figure) else thing
    root.matrix_world = Matrix.Translation(V(at)) @ Matrix((y.cross(z), y, z)).transposed().to_4x4() @ Matrix.Scale(size, 4)
    bpy.context.view_layer.update()
    return thing


def wield(f, sword, at, way, flat=(0, -1, 0), hands="rl", poles=((.6, -.5, -1), (-.6, -.5, -1))):
    """The sword's grip at a point of the world, the blade along `way`, one or both hands round it."""
    way = V(way).normalized()
    turned(sword, at, way, flat)
    for k, side in enumerate(hands):
        grip, side = V(at) - way * .15 * k, "_" + side
        pole = poles[0 if side == "_r" else 1]
        f.reach(side, grip, pole)
        along = (f.spot("hand" + side) - f.spot("lowerarm" + side)).normalized()
        f.reach(side, grip - along * .085, pole).fingers(side, .95)
        along = (f.spot("hand" + side) - f.spot("lowerarm" + side)).normalized()
        across = way.cross(along)
        f.palm(side, along, across if side == "_r" else -across, own=False)
    return sword


def night(k=1., tint="9aa6ff"):
    """A picture by moonlight."""
    return lambda a: ink.grade(a, expose=.62 * k, sat=.72, contrast=1.06, tint=tint)


def stick(s, points, r, colour, glow=0., r1=None):
    """A thin round thing through points of the world, r thick at its start and r1 at its end: a brush, a thread, a rope."""
    from stagekit import bpy, lin, toon
    data = bpy.data.curves.new("Stick", "CURVE")
    data.dimensions, data.bevel_depth, data.bevel_resolution, data.use_fill_caps = "3D", 1., 3, True
    line = data.splines.new("POLY")
    line.points.add(len(points) - 1)
    for i, q in enumerate(points):
        t = i / (len(points) - 1)
        line.points[i].co, line.points[i].radius = (*q, 1), r + ((r if r1 is None else r1) - r) * t
    m = bpy.data.materials.new("Stick")
    toon(m, s.look, lin(colour), glow=glow)
    data.materials.append(m)
    return s.link(bpy.data.objects.new("Stick", data))


def sheet(s, name, colour, corners, glow=0.):
    """One flat many-sided face in one colour."""
    from stagekit import bpy, lin, toon
    data = bpy.data.meshes.new(name)
    data.from_pydata([tuple(c) for c in corners], [], [tuple(range(len(corners)))])
    m = bpy.data.materials.new(name)
    toon(m, s.look, lin(colour), glow=glow)
    data.materials.append(m)
    return s.link(bpy.data.objects.new(name, data))


def golden(a):
    return ink.grade(np.clip(a, 0, 1) ** .72, sat=1.25, tint="ffe6b0", expose=1.10)


MOON = look(edge=.9, rim="9fb8ff")


def flatly(a, colour):
    """Only the shape of a cut-out, in one colour."""
    out = a.copy()
    out[..., :3] = ink.rgb(colour)
    return out


# ---- skies --------------------------------------------------------------------------------------------------------------
def clouds(w, h, seed, wide=.30, turns=4):
    """Soft noise, 0 to 1, drawn out sideways."""
    r, a, k = np.random.default_rng(seed), np.zeros((h, w), F), 1.
    for t in range(turns):
        n = max(2, int(2 ** t / wide * .6)), max(2, int(2 ** t / wide * w / h * .35))
        a += _grown(r.random(n).astype(F), w, h) * k
        k *= .55
    a -= a.min()
    return a / a.max()


def _grown(a, w, h):
    y, x = np.linspace(0, a.shape[0] - 1, h), np.linspace(0, a.shape[1] - 1, w)
    j, i = np.minimum(y.astype(int), a.shape[0] - 2), np.minimum(x.astype(int), a.shape[1] - 2)
    v, u = (y - j)[:, None], (x - i)[None]
    v, u = v * v * (3 - 2 * v), u * u * (3 - 2 * u)
    return ((a[j][:, i] * (1 - u) + a[j][:, i + 1] * u) * (1 - v) + (a[j + 1][:, i] * (1 - u) + a[j + 1][:, i + 1] * u) * v).astype(F)


def sky(p, low, high, cloud="ffffff", much=.6, horizon=.6, seed=1, begin=.52):
    """A painted sky for a panel: from `low` at the horizon (share from the top) to `high`, with flat clouds."""
    from drawing import brushed
    y = np.linspace(0, 1, p.h, dtype=F)[:, None]
    t = np.clip(y / horizon, 0, 1)[..., None] ** 1.3
    a = np.broadcast_to(ink.rgb(high) * (1 - t) + ink.rgb(low) * t, (p.h, p.w, 3)).copy()
    c = clouds(p.w, p.h, seed)
    m = ink.smooth(c, begin, begin + .10)[..., None] * much
    lit_ = ink.smooth(c, begin + .08, begin + .3)[..., None]
    a = a * (1 - m) + (ink.rgb(cloud) * (.86 + .14 * lit_)) * m
    return brushed(a, 5)


def moon(p, a, at, r, colour="f6f0ff", halo="8f9cff", stars=140, seed=3):
    """A moon in a sky (its place in the finished panel), with a halo and stars."""
    x, y = p.on(at)
    yy, xx = np.mgrid[0:p.h, 0:p.w].astype(F)
    d = np.hypot(xx - x * p.w, yy - y * p.h) / p.w * p.rest
    a = np.clip(a + ink.rgb(halo) * (np.exp(-(d / (r * 2.6)) ** 2) * .55 + np.exp(-(d / (r * 6)) ** 2) * .22)[..., None], 0, 1)
    q = np.random.default_rng(seed)
    for _ in range(stars):
        i, j, k = int(q.random() * (p.w - 4)) + 1, int(q.random() ** 1.4 * p.h * .7) + 1, q.uniform(.25, .9)
        if d[j, i] > r * 1.3:
            a[j:j + 2, i:i + 2] = np.clip(a[j:j + 2, i:i + 2] + k * .8, 0, 1)
    m = np.clip((r - d) * p.w * .6 + .5, 0, 1)[..., None]
    spots = ink.smooth(clouds(p.w, p.h, 8, .12), .5, .7)[..., None] * .10
    return a * (1 - m) + (ink.rgb(colour) - spots) * m


def skyline(p, a, base, colour, seed=2, tall=.16, count=26):
    """Roofs and towers of a far town before a sky. base: height of their feet in the finished panel, from the top."""
    q, (_, b) = np.random.default_rng(seed), p.on((.5, base))
    yy, xx = np.mgrid[0:p.h, 0:p.w].astype(F)
    x, y, m = xx / p.w, (b * p.h - yy) / p.w, np.zeros((p.h, p.w), F)
    for k in range(count):
        cx, w, h = (k + q.uniform(.2, .8)) / count, q.uniform(.012, .030), tall * q.uniform(.25, 1.) ** 1.5
        d = np.minimum(w - np.abs(x - cx), h - y)
        top = np.minimum((h + w * q.uniform(1.4, 3.6) - y) * .45, 1) - np.abs(x - cx) * 1.1
        m = np.maximum(m, np.clip(np.maximum(d, np.where(y > h - .002, top * .8, -1)) * p.w + .5, 0, 1))
    m = np.where(y < .004, 1., m)[..., None]
    t = np.clip(y / tall, 0, 1)[..., None]
    return a * (1 - m) + ink.rgb(colour) * (.82 + .3 * t) * m


def thorns(s, points, r, seed=0, colour="5b2f9e", light="a259ff"):
    """One root of the tangle through points of the world, r thick where it begins. -> its parts"""
    q = np.random.default_rng(seed)
    n, line = 26, np.array([tuple(v) for v in points], float)
    t = np.linspace(0, len(line) - 1, n)
    i = np.minimum(t.astype(int), len(line) - 2)
    u = (t - i)[:, None]
    more = np.vstack([2 * line[0] - line[1], line, 2 * line[-1] - line[-2]])
    a, b, c, d = (more[i + k] for k in range(4))            # rounded through its points
    path = [V(v) for v in .5 * (2 * b + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * u ** 2 + (3 * b - a - 3 * c + d) * u ** 3) + q.normal(0, r * .22, (n, 3))]
    out = [stick(s, path, r, colour, r1=r * .10)]
    out.append(stick(s, [v + V((0, 0, r * (1 - k / n) * .72)) for k, v in enumerate(path[:-3])], r * .32, light, glow=1.2, r1=r * .05))
    for k in range(2, n - 2, 2):
        way = V(q.normal(0, 1, 3) + (0, 0, .7)).normalized()
        w = r * (1 - k / n)
        out.append(stick(s, [path[k], path[k] + way * w * 1.2, path[k] + way * w * q.uniform(2.6, 4.2)], w * .5, colour, r1=w * .03))
    return out
