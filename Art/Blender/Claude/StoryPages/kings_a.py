"""
The king and those who guarded him, on the pages from the War Front to the Buried Pass: each time a guard has fallen, one moment the two of them
had. Together, and with those of kings_b.py, they tell how he changed: from a young man who did everything with his own hands to an old one who looks at nobody.
They are violet as every memory is; only his crown keeps its gold, and it is whole, for it broke but once (story-boards-2.md).
Between them, two small scenes from everybody's life show what an echo is. And the lands as they are now, without whoever waits there.
"""
import numpy as np

import inkkit as ink
from book import PAPER
from drawing import finish
from inkkit import F
from journey import drummer, from_behind, shard, shine, stand
from memories import remembered_as, token, veil
from opening import chamber
from plants import ball
from scenes import game, GOLD, golden, king, LANDS, lit, moon, put_on, scene, sheet, sky, stick, thorns, V
from stagekit import bpy, CAST, CLIPS, lin, Matrix
from years import season

LANDS["Mill"] = dict(file="MillCourt/MillCourt.blend", paint=dict(water="8f8ad8"), haze=("8a70cc", .75, 14, 60), sun=(2.6, "ffe0c8"), air=("a99be8", .85))     # where the hare is fought; it has no sky of its own
LANDS["MillDay"] = dict(file="MillCourt/MillCourt.blend", paint=dict(water="6fc0d8"), haze=("dcd2f2", .7, 40, 220), sun=(3.5, "ffeccc"), air=("c0ccf0", .9))       # and as it is now, in the morning
LANDS["Mile"] = dict(file="TangledMileLand/TangledMileLand.blend", paint=dict(water="8fa8dc"), haze=("b9aee6", .6, 60, 300), sun=(3.0, "ffdcc8"), air=("a79ee6", .9))


# ---- hands --------------------------------------------------------------------------------------------------------------
def limb(f, a, b, c, goal, pole):
    """As Figure.reach, for those who have other bones than people: the joint c goes to a place of the world, b leans towards `pole` (own axes)."""
    goal, p0, p1, p2 = V(goal), f.spot(a), f.spot(b), f.spot(c)
    l1, l2, d = (p1 - p0).length, (p2 - p1).length, goal - p0
    far = max(abs(l1 - l2) * 1.01, min(d.length, (l1 + l2) * .999))
    d.normalize()
    p = f._axes() @ V(pole)
    p = (p - d * p.dot(d)).normalized()
    k = (l1 * l1 + far * far - l2 * l2) / (2 * far)
    f.aim(a, b, d * k + p * max(0., l1 * l1 - k * k) ** .5, own=False)
    f.aim(b, c, p0 + d * far - f.spot(b), own=False)
    return f


def claps(f, high=1.42, ahead=.36, side=0., open_=.05):
    """Both hands before the breast, on their way together."""
    for q, k in (("_r", 1), ("_l", -1)):
        f.reach(q, V((side + (.045 + open_) * k, ahead, high)), (.7 * k, -.1, -.8), own=True).palm(q, (-.15 * k, .5, .8), (-k, 0, .1)).fingers(q, .08)
    return f


# ---- what you two keep of the lost one ----------------------------------------------------------------------------------------
TAIL = "f0667c"                                             # the tail of his kite (opening.kite_in)
GRIP = -.0135, -.115                                        # of the sword in its own file: its middle in x, where the strip sits on it
_sword = []


def ribbon(s, way, wide, across, colour=TAIL):
    """A strip of cloth along points of the world; across: where its breadth points, one for all or one for each of them."""
    from stagekit import toon
    n = len(way)
    across = [V(q) for q in across] if hasattr(across[0], "__len__") else [V(across)] * n
    wide = [wide] * n if isinstance(wide, (int, float)) else wide
    data = bpy.data.meshes.new("Ribbon")
    data.from_pydata([tuple(V(q) + b.normalized() * w * k) for q, b, w in zip(way, across, wide) for k in (-.5, .5)], [], [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(n - 1)])
    data.materials.append(toon(bpy.data.materials.new("Ribbon"), s.look, lin(colour)))
    return s.link(bpy.data.objects.new("Ribbon", data))


def grip_strip(s, of, wind=(.35, .1), long=.36):
    """
    The torn strip of the kite's tail on a sword's grip, where it stays from WarFront's third page on.
    of: one of you with the sword on his back (scenes.slung) or in his hand, or the sword itself (s.cast("Sword")). To be called last,
    when everybody stands as he should; the strip then belongs to the figure and is drawn with it.
    wind: where its two ends blow, as the camera sees it: to the right, and up (1 is as strong as its weight). long: of the ends, in metres.
    """
    o = next(o for o in of.meshes if o.name.startswith(("Sword", "Greatsword")) and not o.hide_render)
    if not _sword:                                          # both swords are one mesh; the one in the guard's file only lies elsewhere
        w = s.cast("Sword")
        _sword.extend(tuple(v.co) for v in w.meshes[0].data.vertices)
        for q in (*w.objects, w.root):
            s.mine.remove(q)
            bpy.data.objects.remove(q)
    known, here = np.array(_sword), np.array([tuple(o.matrix_world @ v.co) for v in o.data.vertices])
    assert len(known) == len(here)
    m, *_ = np.linalg.lstsq(np.c_[known, np.ones(len(known))], here, rcond=None)
    assert np.abs(np.c_[known, np.ones(len(known))] @ m - here).max() < .004, "not the sword that is known here"
    put = lambda x, y, z: V(np.array([x, y, z, 1.]) @ m)
    size = np.linalg.norm(m[2])
    along = V(m[2]).normalized()
    x0, z0 = GRIP
    made, turns = [], np.linspace(0, 2 * np.pi * 2.6, 40)
    made.append(ribbon(s, [put(x0 + np.cos(a) * .030, np.sin(a) * .029, z0 - .030 + .060 * i / 39) for i, a in enumerate(turns)], .034 * size, along))
    cam = s.cam.matrix_world
    right, near = cam.to_3x3() @ V((1, 0, 0)), (cam.translation - put(x0, 0, z0)).normalized()
    out = (near - along * near.dot(along)).normalized()     # the knot is on the side that is seen
    knot = put(x0, 0, z0) + out * .040 * size
    made.append(stick(s, [knot - along * .020 * size, knot + along * .020 * size], .021 * size, TAIL, r1=.017 * size))
    fall = (right * wind[0] + V((0, 0, wind[1] - 1))).normalized()
    for k, l in ((-1, 1.), (1, .78)):
        side = fall.cross(near).normalized()
        q = [knot + (fall * t + side * k * (.16 * t + .05 * np.sin(5 * t)) + near * .05 * np.sin(3.1 * t)) * long * l * size for t in np.linspace(0, 1, 11)]
        made.append(ribbon(s, q, [.040 * size * (1 + .25 * t) for t in np.linspace(0, 1, 11)], [side + near * .5 * np.sin(4 * t + k) for t in np.linspace(0, 1, 11)]))
    of.objects = [*of.objects, *made]
    bpy.context.view_layer.update()
    return of


# ---- the hare's: the feast at the mill -----------------------------------------------------------------------------------
def mill_wheel(s, at, r=2.9, wide=1.0, spokes=10):
    """The wheel as it was, whole; its axle lies along x."""
    at, wood, dark, out = V(at), "8a5a40", "6b4334", []
    on = lambda a, r_, x: at + V((x, np.cos(a) * r_, np.sin(a) * r_))
    for x in (-wide / 2, wide / 2):
        for r_, thick in ((r, .15), (r * .80, .07)):
            out.append(stick(s, [on(a, r_, x) for a in np.linspace(0, 2 * np.pi, 49)], thick, wood))
        for k in range(spokes // 2):
            a = np.pi * k / (spokes // 2) + .12
            out.append(stick(s, [on(a, r, x), on(a + np.pi, r, x)], .085, dark))
    for k in range(20):
        a = 2 * np.pi * k / 20
        c, e = on(a, r * .92, 0), on(a, 1, 0) - at
        w, q = V((wide / 2 + .06, 0, 0)), e * .26
        out.append(sheet(s, "Paddle", wood, [c - w - q, c + w - q, c + w + q, c - w + q]))
    return out + [stick(s, [at - V((wide * .9, 0, 0)), at + V((wide * .9, 0, 0))], .22, "d9a445")]


def lamps_on(s, a, b, n=7, sag=.55, size=.085):
    """A line with lanterns from post to post. -> things, where the lights are"""
    a, b = V(a), V(b)
    way = [a.lerp(b, t) - V((0, 0, sag * 4 * t * (1 - t))) for t in np.linspace(0, 1, 21)]
    out, at = [stick(s, way, .014, "3a2a4c")], []
    for k in range(n):
        q = a.lerp(b, (k + .5) / n) - V((0, 0, sag * 4 * (k + .5) / n * (1 - (k + .5) / n) + size * 1.5))
        out.append(ball(s, q, (size, size, size * 1.25), ("ffd070", "ffb458")[k % 2], glow=1.5))
        at.append(q)
    return out, at


class Set:
    """Places before the camera: how far to the right, how far beyond the middle and how high, in metres."""

    def __init__(self, s, middle, eye, flat=None):
        self.s, self.m, self.flat = s, V(middle), flat
        self.d = V((middle[0] - eye[0], middle[1] - eye[1], 0)).normalized()
        self.r = V((self.d.y, -self.d.x, 0))

    def __call__(self, u, d=0., h=None):
        """h: over the middle's own ground; without it on the ground that is there."""
        q = self.m + self.r * u + self.d * d
        q.z = self.m.z + h if h is not None else self.flat if self.flat is not None else self.s.ground(q.x, q.y)
        return q


STANDS = dict(Porter="PorterStand", Customer="ShopIdle", Fishmonger="FishLook", Salter="PorterStand")


def villager(s, name, at, to, turn=0., size=1., share=.5, **paint):
    f = s.cast(name, **paint).clip(STANDS[name], share=share).hide("Prop")
    return f.at(*at, size=size).look(to, turn)


@scene("WarFront", "king", "Mill")
def the_dance(p, s):
    """The young king has the hare by both paws, and they go round and round; the whole village claps."""
    m = V((-.6, .2, 0))
    m.z = s.ground(m.x, m.y)
    eye = m + V((4.4, 6.1, 1.25))
    p.eye(s, eye, m + V((0, 0, 1.45)), 54)
    lit(s, "Mill", 58, 34, 1.1)
    s.without("MC_Wheel", "MC_LowWall")
    on = Set(s, m, eye, m.z)
    wheel = mill_wheel(s, (-9.2, -5.4, 2.0))
    h = s.cast("Hare").clip("Haymaker", share=.30)
    for o in h.meshes:                                      # red its eyes are only now
        for q in o.data.materials:
            if "eye" in q.name:
                q["wash"], q["lit"] = (1., 1., 1.), 1.
    h.paint(only=("eye",), flat=lin("ffc84a"), glow=1.1)
    way = on(-2, -.5) - on(.88, .0)
    h.at(*on(.88, .0), size=.80, yaw=np.degrees(np.arctan2(-way.x, way.y)), tip=10)
    h.turn("HindShinL", (1, 0, 0), -30)
    k, c = king(s, age=1)
    way = on(2, -2.2) - on(-.8, 0)
    k.clip("Run", share=.2).at(*on(-.47, -.05), yaw=np.degrees(np.arctan2(-way.x, way.y)), tip=8).bow(-9).nod(2, 0, -8)
    hold = on(-.02, -.36, 1.42), on(-.02, .26, 1.86)        # where they hold each other: before and behind
    for side, q in (("L", hold[0]), ("R", hold[1])):
        limb(h, f"Fore{side}", f"ForeShin{side}", f"ForePaw{side}", q + on.r * .20 + V((0, 0, .03)), (0, -.3, -1))
        h.aim(f"ForePaw{side}", f"ForeShin{side}", h.spot(f"ForeShin{side}") - h.spot(f"ForePaw{side}"), own=False)
        q[:] = h.spot(f"ForePaw{side}") - on.r * .10
    for side, q, pole in (("_r", hold[0], (.7, -.2, -1)), ("_l", hold[1], (-.7, -.2, -1))):
        k.reach(side, q, pole).fingers(side, .6)
    put_on(k, c)
    folk = [villager(s, n, on(u, d), on(.1, 0), size=z) for n, u, d, z in (("Fishmonger", -3.3, 1.2, 1.), ("Customer", -2.3, 1.9, 1.), ("Porter", -.05, 3.3, 1.02), ("Salter", 1.15, 3.0, .98), ("Customer", 2.9, 1.9, .96), ("Porter", 3.9, 1.2, 1.))]
    for i, f in enumerate(folk):
        if f.name.startswith("Customer"):                   # she has her basket on the arm: she waves
            f.reach("_r", V((.34, .16, 1.86)), (1, 0, -.4), own=True).palm("_r", (.1, .1, 1), (0, 1, 0)).fingers("_r", .05)
        else:
            claps(f, (1.42, 1.30, 1.72, 1.40, 1.45, 1.38)[i], .34, 0, (.10, .02, .12, .04, .10, .02)[i])
    strings, lights = [], []
    for a, b, n in ((on(-5.2, 3.4, 3.8), on(-.9, 4.6, 3.6), 7), (on(-.9, 4.6, 3.6), on(5.6, 3.0, 3.9), 8)):
        o, q = lamps_on(s, a, b, n)
        strings, lights = strings + o, lights + q
    posts = [stick(s, [on(u, d, -.2), on(u, d, z)], .07, "5a4038") for u, d, z in ((-5.2, 3.4, 3.9), (-.9, 4.6, 3.7), (5.6, 3.0, 4.0))]
    for q in lights[::3]:
        s.lamp(q - on.d * .6, "ffc070", 40, .1, shadow=False)
    p.back([h, k, c, *folk, *wheel, *posts, *strings], lambda q: ink.grade(remembered_as(q), expose=1.15), sky=sky(p, "c9a0ea", "4a37a0", "e6ccff", .6, .55, 8), come=(0, 0, 1.05))
    p.people([*wheel, *posts], lambda q: ink.grade(remembered_as(q), expose=1.1), come=(0, 0, 1.045))
    p.people(strings, lambda q: ink.grade(q, expose=1.05), come=(0, 0, 1.04), outer=1.)
    p.glow("ffb850", *((q, .035, .55) for q in lights), alpha=(.5, 1))
    p.people(folk, lambda q: ink.grade(q, expose=1.25, sat=.45, tint="c8a4ff"), come=(0, 0, 1.035), outer=1.4)
    p.people([h], lambda q: ink.grade(q, expose=1.18, sat=.6, tint="dcc4ff"), come=(.010, 0, 1.03))
    p.people([k], lambda q: ink.grade(q, expose=1.2, sat=.80, tint="e2ccff"), come=(-.010, 0, 1.03))
    p.people([c], golden, come=(-.010, 0, 1.03))
    p.glow(GOLD, (c.root.matrix_world.translation, .06, .25), alpha=(.3, 1))
    p.drift("petal", 34, "f0d8ff", .012, 5, come=(.06, -.05, 1.12))
    token(p, s, 1, (.075, .80), .16), veil(p, 11, .10)


# ---- what an echo is: the door ------------------------------------------------------------------------------------------
def half(p, left, lean=.035, gap=.0085):
    """0 to 1: one side of a slanted cut down the panel, as the pages are cut."""
    y, x = np.mgrid[0:p.h, 0:p.w].astype(F)
    x, y = ((x / p.w - .5) * p.rest + .5), ((y / p.h - .5) * p.rest + .5)
    d = (x - .5 + (y - .5) * lean * 2) * (-1 if left else 1) - gap
    return np.clip(d * p.w / p.rest / 1.5, 0, 1)


def aside(p, s, k):
    """The same look, moved so that what it is aimed at stands in the middle of the left (-1) or the right half (1)."""
    s.cam.data.shift_x = -k * .25 / p.rest
    bpy.context.view_layer.update()


def cut(a, mask):
    return np.dstack([a[..., :3], (a[..., 3] if a.shape[2] == 4 else 1.) * mask]).astype(F)


def door(s, hinge, wide, high, ajar, colour="3f6f8c", iron="d9a445"):
    """A door leaf of planks; ajar: how far it stands into the house (degrees). -> its parts, where its handle is"""
    hinge, a = V(hinge), np.radians(ajar)
    way, out = V((-np.sin(a), -np.cos(a), 0)), V((np.cos(a), -np.sin(a), 0))
    parts, n = [], 6
    for i in range(n):
        q, w = hinge + way * wide * (i + .5) / n, wide / n * .47
        corner = lambda u, z, d: q + way * u + out * d + V((0, 0, z))
        for d in (0, .07):
            parts.append(sheet(s, "Plank", (colour, "376380")[i % 2], [corner(-w, .02, d), corner(w, .02, d), corner(w, high, d), corner(-w, high, d)]))
    for z in (high * .18, high * .82):
        parts.append(stick(s, [hinge + way * .03 + out * .09 + V((0, 0, z)), hinge + way * wide * .82 + out * .09 + V((0, 0, z))], .035, iron))
    grip = hinge + way * wide * .93 + out * .16 + V((0, 0, 1.04))
    parts.append(stick(s, [grip + V((0, 0, .13)) - out * .07, grip + V((0, 0, .11)), grip - V((0, 0, .11)), grip - V((0, 0, .13)) - out * .07], .022, iron))
    return parts, grip


@scene("WarFront", "echo", "Waking")
def the_door(p, s):
    """A woman pulls her door shut. Years later the house is gone, and what is left of her still pulls it shut."""
    z = s.ground(-17.4, -137.2)
    p.eye(s, (-14.1, -133.95, z + 1.50), (-18.4, -137.45, z + 1.14), 57)
    lit(s, "Waking", -34, 38, .98)
    leaf, grip = door(s, (-18.62, -135.98, z), 1.98, 2.12, 6)
    f = s.cast("Customer").clip("ShopIdle", share=.5)
    f.at(-18.24, -137.86, z, yaw=58, tip=8).bow(6).nod(6, -6)
    f.reach("_r", grip, (.5, -.5, -1)).fingers("_r", .8)
    near = (f.spot("middle_01_r") + f.spot("middle_03_r")) / 2           # her arm is too short for it: she steps nearer, until the handle is in her hand
    f.root.matrix_world = Matrix.Translation(V((*(grip - near).xy, 0))) @ f.root.matrix_world
    bpy.context.view_layer.update()
    def seen(k, things, land):
        aside(p, s, k)
        a = finish(s.shoot(p.w, p.h, behind=[f, *leaf] if things else []), **p.finely(dict(bg="000000", brush=3.2, outer=1.1, inner=.6, far=45, haze=getattr(s, "haze", None))))
        a = land(a)
        if things:
            walls = [o for o in s.land if not o.hide_render and o.type == "MESH"]
            q = finish(s.shoot(p.w, p.h, only=[f, *leaf], holdout=walls), **p.finely(dict(outer=1.7, inner=.85)))
            a = ink.over(a, np.dstack([ink.grade(q[..., :3], expose=1.1), q[..., 3]]))
        return a
    p.painting(np.ones((p.h, p.w, 3), F) * ink.rgb(PAPER))
    season(s, "spring")
    p.painting(cut(seen(-1, True, lambda a: ink.grade(a, expose=1.08, sat=1.05)), half(p, True)))
    season(s, "winter")
    s.without("WK_Cottage", "WK_CottageRoof")
    for o in leaf:
        o.hide_render = True
    snow = "eef0ff"                                         # what is left of the door it was: the sill, and the stump of a post
    for a, b, r, c in (((-18.45, -138.05, .02), (-18.45, -135.95, .0), .07, "6b4a3c"), ((-18.45, -135.80, -.1), (-18.52, -135.76, .34), .13, "6b4a3c"),
                       ((-18.52, -135.76, .32), (-18.52, -135.76, .40), .14, snow), ((-18.45, -137.3, .07), (-18.45, -136.2, .07), .04, snow)):
        stick(s, [V(a) + V((0, 0, z)), V(b) + V((0, 0, z))], r, c)
    p.painting(cut(seen(1, False, lambda a: ink.grade(a, expose=.92, sat=.7, tint="c4c0ff")), half(p, False)), when=(.24, .36))
    f.paint(ghost="9f6cf5")
    q = finish(s.shoot(p.w, p.h, only=[f]), **p.finely(dict(outer=1.7, inner=.85)))
    p.painting(cut(np.dstack([ink.grade(q[..., :3], expose=1.12, sat=1.05, contrast=1.05, tint="dcc4ff"), q[..., 3]]), half(p, False)), when=(.46, .62), alpha=(.2, .84))
    p.glow("c79bff", (f.spot("spine_03"), .16, .42), (f.spot("hand_r"), .05, .5), when=(.46, .66))


# ---- what somebody holds or wears, by itself -------------------------------------------------------------------------------
def parted(f, *bones, keep=True):
    """Takes what hangs on these bones out of a figure. -> it as a thing of its own, as it lies in the model (or None)"""
    import bmesh
    o = max(f.meshes, key=lambda o: len(o.data.polygons))
    away = {g.index for g in o.vertex_groups if g.name in bones}
    theirs = {v.index for v in o.data.vertices if any(g.group in away and g.weight > .5 for g in v.groups)}
    thing = None
    if keep:
        thing = f.stage.link(bpy.data.objects.new("Thing", o.data.copy()))
    for data, gone in ((thing.data if keep else None, lambda i: i not in theirs), (o.data.copy(), lambda i: i in theirs)):
        if data is None:
            continue
        b = bmesh.new()
        b.from_mesh(data)
        bmesh.ops.delete(b, geom=[v for v in b.verts if gone(v.index)], context="VERTS")
        b.to_mesh(data)
        b.free()
        if not keep or data is not thing.data:
            o.data = data
    return thing


# ---- the lady's: he kneels before her --------------------------------------------------------------------------------------
def dark_plumes(f, tint=(.045, .17, .135)):
    """The white plumes on her shoulders in the green of her coat: under her chin, as one sees her here, they would be a beard."""
    from collections import defaultdict
    o = max(f.meshes, key=lambda o: len(o.data.polygons))
    o.data = m = o.data.copy()
    shade = m.color_attributes["Shade"]
    up = {v: v for v in range(len(m.vertices))}
    def first(v):
        while up[v] != v:
            up[v] = v = up[up[v]]
        return v
    for e in m.edges:
        a, b = first(e.vertices[0]), first(e.vertices[1])
        if a != b:
            up[a] = b
    pieces = defaultdict(list)
    for loop in m.loops:
        pieces[first(loop.vertex_index)].append(loop.index)
    for some in pieces.values():
        c = np.mean([shade.data[i].color[:3] for i in some], axis=0)
        x = np.mean([m.vertices[m.loops[i].vertex_index].co.x for i in some])
        if c.min() > .30 and c.max() - c.min() < .12 and .15 < abs(x) < .46:
            for i in some:
                q = shade.data[i].color
                shade.data[i].color = (q[0] * tint[0], q[1] * tint[1], q[2] * tint[2], q[3])
    return f


@scene("SaltPans", "king", "Coast")
def he_kneels(p, s):
    """The king kneels, not she: he puts the crook she guards the coast with into her hand. She turns her face away, so that he does not see it."""
    x, y = -24.5, -430.
    m = V((x, y, s.ground(x, y)))
    eye = m + V((2.3, -5.0, 1.15))
    p.eye(s, eye, m + V((0, 0, 1.06)), 57)
    lit(s, "Coast", 60, 30, 1.05)
    on = Set(s, m, eye, m.z)
    lady = s.cast("Lady").clip("Guard", share=0.)
    crook = parted(lady, "Hook")                            # upright, its foot in the middle, the bow of it across the picture
    crook.data.transform(Matrix.Translation((.26, 0, .6)) @ Matrix(((1, 0, 0, 0), (0, 0, 1, 0), (0, -1, 0, 0), (0, 0, 0, 1))) @ Matrix.Translation((0, 0, .28)))
    crook.matrix_world = Matrix.Translation(on(.02, 0)) @ Matrix.Rotation(np.arctan2(on.r.y, on.r.x), 4, "Z") @ Matrix.Rotation(np.radians(3), 4, "Y") @ Matrix.Scale(.84, 4)
    dark_plumes(lady)
    stand(s, lady, *on(.60, .06).xy).look(on(-1, -.1))
    lady.turn("Torso", (0, 0, 1), 14).turn("Head", (0, 0, 1), 64).turn("Head", (1, 0, 0), 14)
    near, far = sorted((1, -1), key=lambda k: (lady.spot(f"Hand{k}") - m).dot(on.d))
    her_arm(lady, near, on(.06, -.05, 1.32))
    her_arm(lady, far, on(.10, -.02, 1.10))
    k, w = king(s, age=1)
    k.clip("KneelHold", share=.5).at(*on(-.50, 0)).look(on(1, 0))
    k.reach("_r", on(-.03, -.03, 1.02), (.6, -.3, -1)).fingers("_r", .8)
    k.reach("_l", on(-.03, .03, .72), (-.6, -.3, -1)).fingers("_l", .8)
    k.nod(-14)
    put_on(k, w)
    q = p.on(on(.10, 0, 2.0))
    p.back([lady, k, w, crook], remembered_as, sky=moon(p, sky(p, "c9a0ea", "4a37a0", "e6ccff", .5, .62, 8), q, .20, stars=70))
    p.glow("dcc4ff", (q, .26, .30), alpha=(.4, 1))
    p.people([lady], lambda q: ink.grade(q, expose=1.2, sat=.7, tint="e2ccff"), come=(.008, 0, 1.03))
    p.people([k], lambda q: ink.grade(q, expose=1.2, sat=.80, tint="e2ccff"), come=(-.008, 0, 1.03))
    p.people([crook], golden, come=(0, 0, 1.03))
    p.people([w], golden, come=(-.008, 0, 1.03))
    p.drift("mote", 40, "f0d8ff", .006, 5, come=(.05, -.05, 1.10))
    token(p, s, 2, (.075, .80), .16), veil(p, 12, .10)


# ---- the ray's: he lets it go -------------------------------------------------------------------------------------------
def curve(points, n=14):
    """A soft line through all the points (Catmull-Rom)."""
    q = [V(a) for a in points]
    q, out = [q[0] * 2 - q[1], *q, q[-1] * 2 - q[-2]], []
    for a, b, c, d in zip(q, q[1:], q[2:], q[3:]):
        out += [(b * 2 + (c - a) * t + (a * 2 - b * 5 + c * 4 - d) * t * t + (b * 3 - a - c * 3 + d) * t ** 3) * .5 for t in np.linspace(0, 1, n, endpoint=False)]
    return out + [q[-2]]


@scene("Greenwood", "king", "Pans")
def the_ray_goes(p, s):
    """At night he lets the young ray out of his two hands into the sea; its light runs on over the water."""
    m = V((-7.6, -115., .1))
    eye = m + V((1.1, 7.0, 1.75))
    p.eye(s, eye, m + V((0, 0, 1.12)), 50)
    lit(s, "Pans", 62, 34, .8)
    on = Set(s, m, eye)
    x, y, _ = on(-1.18, .1)
    k, w = king(s, age=2)
    k.clip("KneelHold", share=.5).at(x, y, s.ground(x, y)).look(on(2, .1)).bow(14).nod(2)
    at = on(-.50, .06, 1.34)
    for side, q in (("_r", -.08), ("_l", .08)):
        k.reach(side, at + on.d * q - on.r * .08, (.6 if side == "_r" else -.6, -.2, -1)).palm(side, (0, 1, -.1), (0, 0, 1)).fingers(side, .35)
    put_on(k, w)
    r = s.cast("Ray")
    young = on(.12, .1, 1.22)
    r.at(*young, size=.075, lean=0, tip=0).look(on(6, 3.2), 0)
    r.root.matrix_world = r.root.matrix_world @ Matrix.Rotation(np.radians(-50), 4, "Y") @ Matrix.Rotation(np.radians(-10), 4, "X")
    bpy.context.view_layer.update()
    dark = lambda q: ink.grade(remembered_as(q), expose=.74, sat=1.1)
    p.back([k, w, r], dark)
    up = (.715, .25)
    p.glow("f4ecff", (up, .040, 1.6), (up, .034, 1.6), (up, .17, .5), come=(0, 0, 1.05))
    way = [(q.x, q.y) for q in curve([(x, y, 0) for x, y in ((.545, .475), (.60, .575), (.70, .655), (.795, .635), (.775, .575), (.70, .535), (.690, .495), (.712, .455))])]
    p.trail(way[::-1], "cdb2ff", .0050, strength=.85)
    p.people([k], lambda q: ink.grade(q, expose=1.12, sat=.80, tint="dcc8ff"), come=(-.006, 0, 1.03))
    p.people([w], golden, come=(-.006, 0, 1.03))
    p.glow("c9a8ff", (young, .13, .45), (at, .05, .35), alpha=(.3, 1), come=(.02, -.01, 1.03))
    p.people([r], lambda q: ink.grade(q, expose=1.5, sat=1.1, tint="ece0ff"), come=(.02, -.01, 1.03))
    p.glow("f2e8ff", (young, .035, .5), alpha=(.3, 1), come=(.02, -.01, 1.03))
    token(p, s, 3, (.075, .80), .16), veil(p, 13, .10)


# ---- what an echo can do: the saw ---------------------------------------------------------------------------------------
def log(s, a, b, r, bark="7a4a34", wood="e8b878", ring="c98d55"):
    """A felled trunk from a to b, its cut face at a. -> its parts"""
    a, b = V(a), V(b)
    way = (b - a).normalized()
    side = way.cross(V((0, 0, 1))).normalized()
    up = side.cross(way)
    face = lambda k, off: [a - way * off + (side * np.cos(w) + up * np.sin(w)) * r * k * (1 + .03 * np.sin(5 * w + k * 3)) for w in np.linspace(0, 2 * np.pi, 28, endpoint=False)]
    parts = [stick(s, [a, b], r, bark)]
    parts[0].data.bevel_resolution = 9
    for i, k in enumerate((.93, .74, .69, .50, .45, .26, .21)):
        parts.append(sheet(s, "Ring", (wood, ring)[i % 2], face(k, .004 + .003 * i)[::-1]))
    return parts


def long_saw(s, a, b, high=.17, teeth=26):
    """The long saw for two, from hand to hand, its teeth down. -> its parts, where the two handles are"""
    a, b = V(a), V(b)
    way, up = (b - a).normalized(), V((0, 0, 1))
    n = (b - a).length
    top = [a + way * n * q + up * (high * .5 + high * .55 * np.sin(np.pi * q) * -.0) for q in (0, 1)]
    low = []
    for i in range(teeth):
        q = (i + .5) / teeth
        belly = -high * .5 - high * .35 * np.sin(np.pi * q)
        low += [a + way * n * (i / teeth) + up * (belly + .035), a + way * n * q + up * belly]
    parts = [sheet(s, "Saw", "c9d3e4", [*top, b + up * (-high * .5 + .035), *low[::-1]])]
    grips = []
    for e, k in ((a, -1), (b, 1)):
        q = e + way * .03 * k
        parts.append(stick(s, [q - up * .16, q + up * .24], .026, "8a5a34"))
        grips.append(q + up * .08)
    return parts, grips


def sawyer(s, name, at, to, grip, lean, **paint):
    f = s.cast(name, **paint).clip(STANDS[name], share=.5).hide("Prop")
    f.at(*at, tip=lean).look(to).bow(8).nod(4)
    for side, h in (("_r", .09), ("_l", -.07)):
        f.reach(side, V(grip) + V((0, 0, h)), (.7 if side == "_r" else -.7, -.3, -1)).palm(side, (.25 if side == "_l" else -.25, 1, .1), (1 if side == "_l" else -1, 0, 0)).fingers(side, .95)
    return f


@scene("Greenwood", "echo", "Wood")
def the_saw(p, s):
    """A man at the long saw that needs two. At the other end stands somebody who is only remembered, and pulls."""
    m = V((.3, -19.5, 0))
    m.z = s.ground(m.x, m.y)
    eye = m + V((-.35, 4.3, 1.75))
    p.eye(s, eye, m + V((0, 0, 1.08)), 53)
    lit(s, "Wood", 40, 40, 1.05)
    on = Set(s, m, eye, m.z)
    high, r = .86, .34
    trunk = log(s, on(.10, -.62, high), on(-.18, 1.5, high), r)
    for d in (-.35, 1.0):
        q = on(.10 - .13 * (d + .62), d, 0)
        trunk += [stick(s, [q + on.r * .42 * k - V((0, 0, .05)), q - on.r * .30 * k + V((0, 0, high + .12))], .05, "6b4634") for k in (-1, 1)]
    saw, grips = long_saw(s, on(-1.02, 0, high + .20), on(1.02, 0, high + .20))
    a = sawyer(s, "Porter", on(-1.44, .02), on(3, 0), grips[0] - on.r * .03, 13)
    b = sawyer(s, "Fishmonger", on(1.50, .02), on(-3, 0), grips[1] + on.r * .03, -7)
    p.back([a, b, *trunk, *saw], sky=sky(p, "eef2d8", "8fc0e0", "ffffff", .6, .3, 4), without=[b])
    p.people([a, *trunk, *saw], come=(0, 0, 1.035))
    b.paint(ghost="9f6cf5")
    p.people([b], lambda q: ink.grade(q, expose=1.12, sat=1.05, contrast=1.05, tint="dcc4ff"), come=(.02, 0, 1.035), when=(.26, .44), alpha=(.2, .88))
    p.glow("c79bff", (b.spot("spine_03"), .15, .42), (grips[1], .05, .5), when=(.26, .48))
    p.drift("mote", 40, "ffe2a8", .007, 6, come=(.03, -.06, 1.10))


# ---- the stag's: its first bell -----------------------------------------------------------------------------------------
BELLS = [f"bell_{side}{n}" for side in "rl" for n in (1, 2, 3, 4)]


@scene("Highmarch", "king", "Wood")
def the_first_bell(p, s):
    """The stag bows its head, the king stands on the tips of his toes and hangs the first bell on it. It has no other yet."""
    m = V((.2, -20.2, 0))
    m.z = s.ground(m.x, m.y)
    eye = m + V((-.35, 6.1, 1.30))
    p.eye(s, eye, m + V((0, 0, 1.36)), 55)
    lit(s, "Wood", 50, 34, 1.)
    on = Set(s, m, eye, m.z)
    d = s.cast("Stag").clip("Idle", share=0.)
    parted(d, *[n for n in BELLS if n != "bell_r3"], keep=False)
    rest = d.rig.matrix_world @ d.rig.data.bones["bell_r3"].head_local
    bell = parted(d, "bell_r3")
    d.at(*on(1.05, .75), size=.80).look(on(-1.6, -2.6))
    d.turn("neck", (1, 0, 0), -22).turn("head", (1, 0, 0), 6)
    tine = d.spot("bell_r3")
    bell.matrix_world = Matrix.Translation(tine) @ Matrix.Scale(1.3, 4) @ Matrix.Translation(-rest)
    k, w = king(s, age=2)
    at = tine - on.r * .34 + on.d * .06
    k.at(at.x, at.y, m.z + .09, tip=5).look(tine).nod(-30)
    for q in "rl":
        k.turn(f"foot_{q}", (1, 0, 0), 34).turn(f"toe_{q}", (1, 0, 0), -30)
    for side, o in (("_r", -.07), ("_l", .07)):
        k.reach(side, tine + V((0, 0, -.20 if side == "_r" else -.30)) + on.d * o - on.r * .05, (.9 if side == "_r" else -.9, .2, -.3)).fingers(side, .5)
    put_on(k, w)
    p.back([d, k, w, bell], remembered_as, sky=sky(p, "c9a0ea", "4a37a0", "e6ccff", .6, .4, 8))
    p.people([d], lambda q: ink.grade(q, expose=1.15, sat=.6, tint="dcc4ff"), come=(.008, 0, 1.03))
    p.people([k], lambda q: ink.grade(q, expose=1.2, sat=.80, tint="e2ccff"), come=(-.004, .006, 1.03))
    p.people([w], golden, come=(-.004, .006, 1.03))
    p.people([bell], golden, come=(-.004, .012, 1.03))
    p.glow(GOLD, (tine - V((0, 0, .18)), .10, .5), alpha=(.2, 1))
    p.drift("mote", 40, "f0d8ff", .006, 5, come=(.05, -.05, 1.10))
    token(p, s, 4, (.075, .80), .16), veil(p, 14, .10)


# ---- between two of them: nobody comes to the table any more ----------------------------------------------------------------
def box(s, at, size, colour, turn=None):
    """A block with its middle in `at`; turn: a matrix for its corners (own axes)."""
    from stagekit import toon
    x, y, z = (v / 2 for v in size)
    corners = [V((a * x, b * y, c * z)) for a in (-1, 1) for b in (-1, 1) for c in (-1, 1)]
    data = bpy.data.meshes.new("Box")
    data.from_pydata([tuple(V(at) + (turn @ c if turn else c)) for c in corners], [], [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)])
    m = bpy.data.materials.new("Box")
    toon(m, s.look, lin(colour))
    data.materials.append(m)
    return s.link(bpy.data.objects.new("Box", data))


def chair(s, x, y, yaw, cloth="7a2f3c", wood="6d4636"):
    """A high chair, its back away from where it looks (yaw 0: it looks along +y)."""
    turn = Matrix.Rotation(np.radians(yaw), 3, "Z")
    put = lambda q, size, colour: box(s, V((x, y, 0)) + turn @ V(q), size, colour, turn)
    out = [put((u, v, .23), (.07, .07, .46), wood) for u in (-.23, .23) for v in (-.22, .22)]
    out += [put((0, 0, .48), (.56, .54, .08), wood), put((0, .01, .545), (.46, .44, .06), cloth)]
    out += [put((u, -.25, .90), (.075, .07, .90), wood) for u in (-.245, .245)]
    out += [put((0, -.25, 1.30), (.56, .06, .12), wood), put((0, -.25, .95), (.42, .045, .56), cloth)]
    return out + [ball(s, V((x, y, 1.40)) + turn @ V((u, -.25, 0)), .055, "d9a445") for u in (-.245, .245)]


def cup(s, x, y, z, over=False, colour="d9a445"):
    if over:
        return [stick(s, [(x - .09, y, z + .045), (x + .06, y + .03, z + .05)], .035, colour, r1=.055)]
    return [stick(s, [(x, y, z), (x, y, z + .015)], .045, colour), stick(s, [(x, y, z), (x, y, z + .08)], .014, colour), stick(s, [(x, y, z + .08), (x, y, z + .18)], .035, colour, r1=.055)]


@scene("MusterGround", "king", "Room")
def nobody_comes(p, s):
    """The table where they all sat is empty. The king stands at the window with his back to it, and has eyes for his map alone."""
    p.eye(s, (-1.20, -2.45, 2.30), (.30, 4.2, 1.34), 54)
    chamber(s, "Sky_Night", moon=2.1, fire=0.)
    s.without("Room_Candles")
    s.lamp((-1.5, -1.2, 3.4), "b4acff", 230, .6)
    s.lamp((.2, 4.9, 3.6), "a9a4ff", 90, .5)
    things = []
    for x, y, yaw, cloth in ((-.70, .62, 4, "4f8f6a"), (.62, .50, -14, "5f7fc8"), (-1.78, 1.95, -86, "c9b28a"), (1.80, 1.80, 98, "8a5fc0"), (-.62, 3.30, 176, "a8474f")):
        things += chair(s, x, y, yaw, cloth)
    for x, y, over in ((-.68, 1.45, 0), (.60, 1.42, 1), (-1.05, 2.02, 0), (1.05, 1.90, 0), (-.60, 2.62, 0)):
        things += cup(s, x, y, .925, over)
    # His desk by the window, with the map on it and the only candle that burns.
    dx, dy = 1.80, 4.75
    tilt = Matrix.Rotation(np.radians(-24), 3, "Y")
    desk = [box(s, (dx, dy, .50), (.16, .16, 1.0), "6d4636"), box(s, (dx, dy, .04), (.55, .60, .08), "6d4636"), box(s, (dx, dy, 1.06), (.88, 1.20, .05), "7d5140", tilt)]
    m = s.cast("Map").show("Map_Sheet", *(f"Map_{n}" for n in ("Coast", "Pans", "Wood", "March", "Pass", "Forge", "Fen", "Capital", "Valley")), *(f"Map_{k}_{i + 1}" for i in range(2) for k in ("Tangle", "Stain")))
    m.root.matrix_world = Matrix.Translation(V((dx, dy, 1.09))) @ tilt.to_4x4() @ Matrix.Rotation(np.radians(-90), 4, "Z") @ Matrix.Scale(.46, 4)
    bpy.context.view_layer.update()
    flame = V((dx + .46, dy + .30, 1.62))
    candle = [stick(s, [flame - V((0, 0, .34)), flame - V((0, 0, .06))], .035, "f2ead8"), stick(s, [flame - V((0, 0, 1.6)), flame - V((0, 0, .34))], .025, "d9a445"), ball(s, flame, (.030, .030, .065), "ffd070", glow=2.)]
    s.lamp(flame - V((.12, 0, 0)), "ffb060", 34, .05)
    k, c = king(s, age=3)
    k.at(.98, 4.72, 0).look((dx + 2, 4.75, 0)).bow(16).nod(16)
    k.reach("_r", (dx - .24, dy - .30, 1.03), (.8, -.4, -.4)).reach("_l", (dx - .24, dy + .30, 1.03), (-.8, -.4, -.4))
    for side in ("_r", "_l"):
        k.palm(side, (0, 1, -.1), (0, 0, -1)).fingers(side, .15)
    put_on(k, c)
    everybody = [k, c, m, *desk, *candle, *things]
    p.back(everybody, lambda q: ink.grade(remembered_as(q), expose=1.12), come=(0, 0, 1.05))
    p.people([m, *desk, *candle], lambda q: ink.grade(q, expose=1.08, sat=.75, tint="e6ccff"), come=(.004, 0, 1.045))
    p.people([k], lambda q: ink.grade(q, expose=1.12, sat=.80, tint="e2ccff"), come=(.004, 0, 1.045))
    p.people([c], golden, come=(.004, 0, 1.045))
    p.glow("ffb850", (flame, .16, .55), (flame, .03, .8), alpha=(.6, 1), come=(.004, 0, 1.045))
    p.people(things, lambda q: ink.grade(q, expose=1.12, sat=.55, tint="ccb2ff"), come=(-.012, .004, 1.03))
    p.drift("mote", 50, "d9ccff", .005, 5, come=(.03, .04, 1.08))
    veil(p, 15, .10)


# ---- the captain's: his word --------------------------------------------------------------------------------------------
@scene("BuriedPass", "king", "Muster")
def his_word(p, s):
    """She waits for his word before all her men. He reads on; only his arm says where they are to go: into the pass."""
    m = V((-3.0, -6.6, 0))
    m.z = s.ground(m.x, m.y)
    eye = m + V((1.25, 5.3, 1.45))
    p.eye(s, eye, m + V((0, 0, 1.33)), 58)
    lit(s, "Muster", 48, 32, 1.)
    s.without("MG_Crowd")
    on = Set(s, m, eye, m.z)
    gate = on(-6, 1.6, 1.75)                                # as far to the side as the picture needs to show his arm
    d = drummer(s, "Halt", 0).at(*on(1.10, .55)).look(on(-2, .1))
    d.turn("Head", (1, 0, 0), 24)
    men = []
    for j in range(3):
        for i in range(4):
            q = on(2.0 + 1.25 * i - .15 * j, 2.6 + 1.7 * j)
            men.append(stand(s, s.cast("Wayguard").clip("Idle", share=(.21 * i + .33 * j) % 1), q.x, q.y).look(on(-3, 2.6 + 1.7 * j)))
    k, c = king(s, age=4)
    k.at(*on(-.55, -.15)).look(on(-.6, -5)).nod(24, 0)
    a = k.spot("upperarm_r")                                # the whole arm, and one finger
    way = (gate - a).normalized()
    k.reach("_r", a + way * 2, (.5, 0, -1)).palm("_r", way, (0, 0, -1), own=False).fingers("_r", 1.)
    for b in k.rig.pose.bones:
        if b.name.startswith("index") and b.name.endswith("_r"):
            b.matrix_basis.identity()
    bpy.context.view_layer.update()
    paper = on(-.44, -.62, 1.16)
    k.reach("_l", paper + on.r * .16 - V((0, 0, .05)), (-.8, -.4, -.7)).fingers("_l", .7)
    put_on(k, c)
    up, out = (on.d * .5 + V((0, 0, 1))).normalized(), on.r
    sheets = [sheet(s, "Paper", "f4ead2", [paper + out * a * .17 + up * b * .22 for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))])]
    sheets += [stick(s, [paper + out * -.19 + up * b * .22, paper + out * .19 + up * b * .22], .018, "e0cfa8") for b in (-1, 1)]
    p.back([d, k, c, *men, *sheets], remembered_as)
    p.people(men, lambda q: ink.grade(q, expose=1.15, sat=.5, tint="c8b0ff"), come=(.004, 0, 1.04), outer=1.1, inner=.5)
    p.people([d], lambda q: ink.grade(q, expose=1.18, sat=.62, tint="dcc4ff"), come=(.006, 0, 1.03))
    p.people([k, *sheets], lambda q: ink.grade(q, expose=1.2, sat=.80, tint="e2ccff"), come=(-.008, 0, 1.03))
    p.people([c], golden, come=(-.008, 0, 1.03))
    p.drift("mote", 70, "f0ecff", .006, 6, come=(.10, -.06, 1.12))
    veil(p, 16, .10)


# ---- what an echo can do for you: the courier's leap --------------------------------------------------------------------------
CAST["Courier"], CLIPS["Courier"] = CAST["Porter"], "Guard"      # the man of the carriers, with the guards' way to run and to leap


def courier(s, share, **paint):
    """In the colours of the post: what is red on the man of the carriers is a green scarf and a yellow waistcoat on him."""
    f = s.cast("Courier", **paint).clip("Sprint_Loop", share=share).hide("Prop")
    for o in f.meshes:
        if "Shade" in o.data.color_attributes:
            o.data = o.data.copy()
            high = max(v.co.z for v in o.data.vertices) - .34
            for i, q in zip(o.data.loops, o.data.color_attributes["Shade"].data):
                r, g, b, k = q.color
                if r > .08 and r > 3.4 * g:
                    q.color = (r * .14, r * .50, r * .20, k) if o.data.vertices[i.vertex_index].co.z > high else (min(1., r * 1.75), min(1., r * .98), r * .10, k)
    return f


def broken_road(s, at, edge, far, k, seed, colours=("cdb592", "bea37f", "d8c4a2", "b39775")):
    """A road on an arch, broken off at `edge`; it goes on to `far`. k: on which side of the gap it lies. at(along, across, height)"""
    q, out = np.random.default_rng(seed), []
    a, b, c = at(1, 0, 0) - at(0, 0, 0), at(0, 1, 0) - at(0, 0, 0), V((0, 0, 1))
    turn = Matrix((a, b, c)).transposed()
    def stone(u0, u1, w0, w1, h0, h1, colour=None):
        u0, u1 = sorted((u0, u1))
        out.append(box(s, at((u0 + u1) / 2, (w0 + w1) / 2, (h0 + h1) / 2), (u1 - u0 - .045, w1 - w0 - .045, h1 - h0 - .03), colour or colours[q.integers(len(colours))], turn))
    for j, (w0, w1) in enumerate(((-1.0, -.35), (-.35, .35), (.35, 1.0))):    # the flags one walks on
        u = edge + k * (0, .22, .10)[j]
        while (far - u) * k > 0:
            n = u + k * q.uniform(.55, .95)
            stone(u, n, w0, w1, -.20, 0)
            u = n
    for w0, w1 in ((-1.16, -.94), (.94, 1.16)):             # a low kerb
        u = edge + k * (.30 if w0 < 0 else .05)
        while (far - u) * k > 0:
            n = u + k * q.uniform(.6, .9)
            stone(u, n, w0, w1, -.22, .16 + q.uniform(-.02, .02), colours[3])
            u = n
    for j in range(9):                                      # the wall under it goes back the way the arch did
        h1 = -.20 - j * .36
        u = edge + k * (.10 + .06 * j * j + q.uniform(-.06, .10))
        while (far - u) * k > 0:
            n = u + k * q.uniform(.5, 1.0)
            stone(u, n, -.92, .92, h1 - .36, h1)
            u = n
    return out


def satchel(s, f, letters=()):
    """His bag for the letters, at his right side, and its strap over the other shoulder."""
    hip, chest = f.spot("pelvis"), f.spot("spine_03")
    axes = f._axes()
    x, y = axes @ V((1, 0, 0)), axes @ V((0, 1, 0))
    z = (chest - hip).normalized()
    at = hip + x * .235 - y * .10 - z * .02
    turn = Matrix((y, -x, z)).transposed()
    out = [box(s, at, (.36, .13, .27), "8a5230", turn), box(s, at + x * .012 + z * .075, (.385, .145, .15), "a86a3c", turn),
           box(s, at + x * .09 - z * .02, (.06, .02, .06), "e0b050", turn)]
    way = [at + z * .10 - y * .12, hip + x * .16 + y * .16 + z * .22, chest + y * .17 + z * .02, f.spot("clavicle_l") + y * .07 + z * .10 - x * .10,
           chest - y * .15 - x * .05 + z * .05, hip + x * .17 - y * .18 + z * .20, at + z * .10 - y * .12]
    return out + [stick(s, curve(way, 8), .022, "6b3c24")]


def scarf_ends(s, f, back, colour):
    """The two ends of the scarf on his head, flying behind him."""
    knot, up, out = f.spot("Head") + back * .15 + V((0, 0, .10)), V((0, 0, 1)), []
    for rise, far in ((.11, .36), (-.03, .30)):
        line = [knot + back * far * t + up * (rise * t + .035 * np.sin(t * 6.5)) for t in np.linspace(0, 1, 9)]
        wide = [.022 + .035 * t for t in np.linspace(0, 1, 9)]
        out.append(sheet(s, "Scarf", colour, [q + up * w for q, w in zip(line, wide)] + [line[-1] - back * .07] + [q - up * w for q, w in zip(line[::-1], wide[::-1])]))
    return out


def letter(s, at, turn, tilt, size=.17):
    """One that has flown out of the bag, its seal towards us."""
    r = Matrix.Rotation(np.radians(turn), 3, "Z") @ Matrix.Rotation(np.radians(tilt), 3, "Y") @ Matrix.Rotation(np.radians(14), 3, "X")
    on = lambda x, z, d=0.: V(at) + r @ V((x * size, d, z * size))
    return [sheet(s, "Letter", "fbf3e2", [on(-1, -.66), on(1, -.66), on(1, .66), on(-1, .66)]),
            stick(s, [on(-1, .66, .004), on(0, -.06, .004), on(1, .66, .004)], .006, "b9a07c"), ball(s, on(0, -.04, 0), (size * .17, size * .06, size * .17), "c8382e", detail=1)]


@scene("TangledMile", "echo", "Early")
def the_leap(p, s):
    """The road is broken, and the gap too wide for anybody. A courier leaps all the same: his own echo is behind him and pushes."""
    m = V((0, -150., 29.))
    eye = m + V((-2.0, -5.7, 1.25))
    p.eye(s, eye, m + V((.20, 0, .34)), 58)
    lit(s, "Early", 52, 38, 1.05)
    on = Set(s, m, eye, m.z)
    a = (on.r * .93 - on.d * .36).normalized()
    b = V((-a.y, a.x, 0))
    at = lambda u, w, h: m + a * u + b * w + V((0, 0, h))
    road = broken_road(s, at, -1.70, -9., -1, 3) + broken_road(s, at, 2.10, 9., 1, 8)
    f = courier(s, .10)
    f.at(*at(.42, 0, .42), tip=10).look(at(9, 0, .42)).nod(-14)
    e = courier(s, .10)
    e.at(*at(-.58, 0, .24), tip=16).look(at(9, 0, .22)).nod(-8)
    back = f.spot("spine_03") - a * .17
    for side, k in (("_r", 1), ("_l", -1)):
        e.reach(side, back - b * .11 * k, (.6 * k, 0, -1)).palm(side, (0, 1, 0), (0, 0, 1)).fingers(side, .05)
    tips = (e.spot("middle_03_r") + e.spot("middle_03_l")) / 2
    e.root.matrix_world = Matrix.Translation(a * (f.spot("spine_03") - a * .21 - tips).dot(a)) @ e.root.matrix_world     # so near that both hands lie on his back
    bpy.context.view_layer.update()
    f.reach("_l", f.spot("spine_03") + a * .8 + b * .1 + V((0, 0, .35)), (-.5, 0, -1)).fingers("_l", .15)
    f.reach("_r", f.spot("spine_03") - a * .10 - b * .42 + V((0, 0, .55)), (.3, 0, -1)).fingers("_r", .15)
    bag = satchel(s, f) + scarf_ends(s, f, -a, "3f8a4c")
    ends = scarf_ends(s, e, -a, "a574f8")
    yaw = np.degrees(np.arctan2(a.y, a.x))
    mail = [o for u, w, h, t, q in ((-.72, -.50, 2.02, 14, 24), (-1.50, -.45, 1.80, -20, -18), (-2.1, -.3, 2.12, 24, 40)) for o in letter(s, at(u, w, h), yaw + t, q)]
    p.back([f, e, *ends, *road, *bag, *mail], lambda q: ink.grade(q, expose=1.04, sat=1.3, contrast=1.06), sky=sky(p, "cfe4f4", "5f9fe4", "ffffff", .75, .6, 9), without=[e, *ends])
    p.people(road, come=(0, 0, 1.035), outer=1.4)
    p.people([f, *bag], come=(.03, -.015, 1.04))
    p.people(mail, come=(-.03, -.02, 1.05), outer=1.)
    e.paint(ghost="9f6cf5")
    p.people([e, *ends], lambda q: ink.grade(q, expose=1.12, sat=1.05, contrast=1.05, tint="dcc4ff"), come=(-.02, 0, 1.035), when=(.22, .38), alpha=(.2, .88))
    p.glow("b37cff", (e.spot("spine_03"), .15, .26), (back, .055, .42), when=(.22, .42))
    p.drift("mote", 40, "ffe2a8", .007, 6, come=(.03, -.06, 1.10))


@scene("TangledMile", "land", "Mile")
def the_mile(p, s):
    """Pieces of a road hang in the air, roots hold them, and high on the other side stands a gate with three seals."""
    gate = game(20, 63, 21.5)
    p.eye(s, (60, -6, 19.0), (0, -47, 9.0), 58)
    lit(s, "Mile", 56, 28, 1.08)
    p.back()
    p.glow("c79bff", ((16, -36, 4), .20, .22))
    p.glow(GOLD, (gate, .12, .5), alpha=(.1, 1))
    m, wide = s.cam.matrix_world, np.tan(s.cam.data.angle_x / 2)
    there = m @ V((-.16 * wide * 6, .30 * wide * 6 * p.h / p.w, -6))      # towards the gate, but so that his arm is seen from here
    p.people(from_behind(p, s, ((.10, .56), (.21, .64)), point=there), land=False, come=(-.02, -.02, 1.04))
    p.drift("mote", 60, "e6d2ff", .005, 4, come=(.08, -.06, 1.12))


# ---- what they remember: the three young ones ---------------------------------------------------------------------------
# As they are in a memory: you two in a breath of your colours, the lost one in a little more light than the others. Only his kite keeps every colour it had.
THEM = lambda q: ink.grade(q, expose=1.2, sat=.62, tint="dcc4ff")
KITE = lambda q: ink.grade(q, expose=1.16, sat=1.2)
DEAR = lambda q: ink.grade(q, expose=1.28, sat=.80, tint="ecd8ff")


def small(s, i, mood="glad", size=.70, clip="Guard_Idle", share=.3):
    """You two as children, long before the masks: the same hair and the same scarves."""
    from faces import bare
    g = bare(s, bool(i), mood).hide("Greatsword").clip(clip, share=share)
    g.rig.pose.bones["Head"].scale = (1.24,) * 3
    g.dye, g.size = 0, size                                 # a memory has its own colours, not those the players choose
    bpy.context.view_layer.update()
    return g


def put(g, at, to, turn=0.):
    """A child stands somewhere and looks to a place (small, folk.aged and folk.child know their own size)."""
    k = getattr(g, "size", None) or g.root.matrix_world.to_scale().x
    return g.at(*at, size=k).look(to, turn)


def his_kite(s, at, size, tilt=-24., turn=0., tail=None, flat=0.):
    """
    The lost one's kite, its front to the camera (turn: away from it, flat: laid back), wherever one is. tilt: how it leans, as the camera sees it.
    tail: points of the world it runs through; without them it hangs down. -> its parts, its lower end
    """
    from endings import kite
    o, = kite(s, (0, 0, 0), size, 0)
    cam = s.cam.matrix_world.translation - V(at)
    # Its front lies along -y; kite() has leaned it by -24 about y already.
    r = Matrix.Translation(V(at)) @ Matrix.Rotation(np.arctan2(cam.x, -cam.y) + np.radians(turn), 4, "Z") @ Matrix.Rotation(np.radians(flat), 4, "X") @ Matrix.Rotation(np.radians(tilt + 24), 4, "Y")
    o.matrix_world = r @ o.matrix_world
    bpy.context.view_layer.update()
    low = o.matrix_world @ min((v.co for v in o.data.vertices), key=lambda q: q.z)      # its lower corner
    way = [low, *map(V, tail)] if tail else [low + V((.05 * size * np.sin(1.6 * k), 0, -.22 * size * k)) for k in range(9)]
    return [o, stick(s, curve(way, 6), .060 * size, TAIL, r1=.034 * size)], low


def feast(p, s, eye, to, fov, side=58, wheel=(-9.2, -5.4, 2.0), strings=(((-5.2, 3.4, 3.8), (-.9, 4.6, 3.6), 7), ((-.9, 4.6, 3.6), (5.6, 3.0, 3.9), 8))):
    """The mill court on the evening of the feast, as in the_dance. -> places, the land's things, the lanterns, their lights"""
    m = V((-.6, .2, 0))
    m.z = s.ground(m.x, m.y)
    eye, to = m + V(eye), m + V(to)
    p.eye(s, eye, to, fov)
    lit(s, "Mill", side, 34, 1.1)
    s.without("MC_Wheel", "MC_LowWall")
    on = Set(s, m, eye, m.z)
    things, lines, lights = mill_wheel(s, wheel), [], []
    for a, b, n in strings:
        o, q = lamps_on(s, on(*a), on(*b), n)
        lines, lights = lines + o, lights + q
    for u, d, z in {e for a, b, _ in strings for e in (a, b)}:
        things.append(stick(s, [on(u, d, -.2), on(u, d, z + .1)], .07, "5a4038"))
    for q in lights[::3]:
        s.lamp(q - on.d * .6, "ffc070", 40, .1, shadow=False)
    return on, things, lines, lights


def feast_back(p, s, figs, things, lines, lights):
    p.back([*figs, *things, *lines], lambda q: ink.grade(remembered_as(q), expose=1.15), sky=sky(p, "c9a0ea", "4a37a0", "e6ccff", .6, .55, 8), come=(0, 0, 1.05))
    p.people(things, lambda q: ink.grade(remembered_as(q), expose=1.1), come=(0, 0, 1.045))
    p.people(lines, lambda q: ink.grade(q, expose=1.05), come=(0, 0, 1.04), outer=1.)
    p.glow("ffb850", *((q, .035, .55) for q in lights), alpha=(.5, 1))


def gold_eyes(h):
    """Red the hare's eyes are only in the violet."""
    for o in h.meshes:
        for q in o.data.materials:
            if "eye" in q.name:
                q["wash"], q["lit"] = (1., 1., 1.), 1.
    return h.paint(only=("eye",), flat=lin("ffc84a"), glow=1.1)


def the_hare(s, clip, share):
    return gold_eyes(s.cast("Hare").clip(clip, share=share))


@scene("WarFront", "caught", "Mill")
def the_kite_is_caught(p, s):
    """The same feast. Three children run after a kite, and it hangs on the hare's ear."""
    on, things, lines, lights = feast(p, s, (3.4, 5.7, 1.05), (.05, 0, 1.25), 59)
    h = the_hare(s, "Reel", .5)
    h.at(*on(1.85, .3), size=.88).look(on(-3, -1.6))
    h.turn("EarR", (1, 0, 0), -58).turn("EarL", (1, 0, 0), -30)
    m = h.matrix("EarR")
    ear = m.translation + (m.to_3x3() @ V((0, 1, 0))).normalized() * .66
    from folk import aged, face_of
    a = aged(s, "boy", 0, 0, 0, "KiteMaker_Stand")
    put(a, on(-.45, -.1), on(1.2, -2.2))
    g, b = small(s, 0, clip="Jog_Fwd_Loop", share=.3), small(s, 1, clip="Jog_Fwd_Loop", share=.75)
    put(g, on(-1.55, -.55), on(1.2, -.9)), put(b, on(-2.45, .25), on(1.2, -.5))
    for f, k in ((a, 1), (g, 0), (b, 1)):
        f.nod(-16)
    a.nod(0, -34)
    a.reach("_r", a.spot("upperarm_r") + on.r * .34 - on.d * .05 + V((0, 0, .05)), (.5, 0, -1)).fingers("_r", .06).reach("_l", a.spot("upperarm_l") + on.r * .24 + V((0, 0, .5)), (-.5, 0, -.6)).fingers("_l", .06)
    g.reach("_r", g.spot("upperarm_r") + on.r * .30 + V((0, 0, .30)), (.5, 0, -.6)).fingers("_r", .1)
    face_of(s, a, "laugh")
    kites, low = his_kite(s, ear + V((-.02, 0, .10)) - on.d * .10, .40, 14, tail=[ear + on.r * u - on.d * d + V((0, 0, z)) for u, d, z in ((.10, .3, -.50), (-.18, .34, -.72), (-.30, .3, -1.05), (-.22, .3, -1.35))])
    figs = [h, a, g, b, *kites]
    feast_back(p, s, figs, things, lines, lights)
    p.people([h], lambda q: ink.grade(q, expose=1.18, sat=.6, tint="dcc4ff"), come=(.010, 0, 1.03))
    p.people([b, g], THEM, come=(-.016, 0, 1.03))
    p.glow("ecd8ff", (a.spot("chest"), .10, .30), come=(-.012, 0, 1.03))
    p.people([a], DEAR, come=(-.012, 0, 1.03), outer=1.4)
    p.people(kites, KITE, come=(.010, .004, 1.03), outer=1.3)
    p.drift("petal", 34, "f0d8ff", .012, 7, come=(.06, -.05, 1.12))
    veil(p, 21, .10)


@scene("WarFront", "back", "Mill")
def he_gives_it_back(p, s):
    """The hare bends down to the smallest of them and gives him the kite back; the two others laugh. It is the one who was taken."""
    on, things, lines, lights = feast(p, s, (-.9, 6.6, 1.0), (-.1, 0, .95), 60, 40, (-9.2, -5.4, 2.0), (((-6.4, 4.0, 3.5), (-1.3, 4.9, 3.1), 8), ((-1.3, 4.9, 3.1), (6.4, 3.6, 3.5), 11)))
    h = the_hare(s, "Defeat", .45)
    h.at(*on(2.45, .35), size=.88).look(on(-3, -1.0)).turn("EarR", (1, 0, 0), 12).turn("EarL", (1, 0, 0), 26)
    from folk import aged, face_of
    a = aged(s, "boy", 0, 0, 0, "KiteMaker_Stand")
    put(a, on(-.30, .10), on(2.0, -1.6))
    at = on(.34, -.10, 1.02)
    near = min("LR", key=lambda q: (h.spot(f"Fore{q}") - on.m).dot(on.d))
    limb(h, f"Fore{near}", f"ForeShin{near}", f"ForePaw{near}", at + on.r * .30 - on.d * .16 - V((0, 0, .10)), (0, -.3, -1))
    h.aim(f"ForePaw{near}", f"ForeShin{near}", h.spot(f"ForeShin{near}") - h.spot(f"ForePaw{near}"), own=False)
    for side, q in (("_r", V((0, 0, -.24))), ("_l", V((0, 0, .02)))):
        a.reach(side, at - on.r * .24 + q * .8 + on.d * (.12 if side == "_l" else -.06), (.5 if side == "_r" else -.5, -.2, -1)).fingers(side, .4)
    a.nod(-6, -14)
    face_of(s, a, "laugh")
    kites, low = his_kite(s, at, .36, -10, 24, tail=[at + on.r * u - on.d * d + V((0, 0, z)) for u, d, z in ((-.04, .10, -.55), (.10, .14, -.80), (-.06, .2, -.98), (.14, .3, -1.0), (.34, .4, -1.0))])
    g, b = small(s, 0), small(s, 1)
    put(g, on(-1.42, .30), on(2, -2.3)), put(b, on(-1.96, .10), on(2, -2.6))
    g.nod(-8, -4, 6), b.nod(-6, -6, -8)
    b.reach("_r", b.spot("upperarm_r") + V((0, 0, .32)) - on.r * .16, (-.6, 0, -.4)).palm("_r", (-.2, .2, 1), (0, 1, 0)).fingers("_r", .05)
    for side, q in (("_r", 1), ("_l", -1)):
        g.reach(side, g.spot("spine_03") + g._axes() @ V((.05 * q, .22, .02)), (.8 * q, -.1, -.8)).palm(side, (-.15 * q, .5, .8), (-q, 0, .1)).fingers(side, .08)
    figs = [h, a, g, b, *kites]
    feast_back(p, s, figs, things, lines, lights)
    p.people([h], lambda q: ink.grade(q, expose=1.18, sat=.6, tint="dcc4ff"), come=(.010, 0, 1.03))
    p.people([b, g], THEM, come=(-.010, 0, 1.03))
    p.glow("ecd8ff", (at, .11, .40), alpha=(.3, 1), come=(-.002, 0, 1.03))
    p.people([a], DEAR, come=(-.002, 0, 1.03), outer=1.4)
    p.people(kites, KITE, come=(-.002, 0, 1.03), outer=1.3)
    p.drift("petal", 34, "f0d8ff", .012, 9, come=(.06, -.05, 1.12))
    veil(p, 22, .10)


def her_crook(s, lady, foot, right, size=.84, lean=3.):
    """Her crook out of her hand and upright, its foot in `foot`, the bow of it towards `right` (as in he_kneels)."""
    crook = parted(lady, "Hook")
    crook.data.transform(Matrix.Translation((.26, 0, .6)) @ Matrix(((1, 0, 0, 0), (0, 0, 1, 0), (0, -1, 0, 0), (0, 0, 0, 1))) @ Matrix.Translation((0, 0, .28)))
    crook.matrix_world = Matrix.Translation(V(foot)) @ Matrix.Rotation(np.arctan2(right.y, right.x), 4, "Z") @ Matrix.Rotation(np.radians(lean), 4, "Y") @ Matrix.Scale(size, 4)
    bpy.context.view_layer.update()
    return crook


def her_turn(lady, bones, at, turn):
    """The Guard-lord's bones all hang on one root: whoever turns her arm takes what follows it along. turn: a 3 x 3 matrix of the world."""
    there = lady.rig.matrix_world
    m = there.inverted() @ Matrix.Translation(at) @ turn.to_4x4() @ Matrix.Translation(-at) @ there
    for b in bones:
        if b in lady.rig.pose.bones:
            lady.rig.pose.bones[b].matrix = m @ lady.rig.pose.bones[b].matrix
    bpy.context.view_layer.update()
    return lady


HERS = ["Torso", "Head", *(f"{n}{k}" for k in (1, -1) for n in ("Upper", "Lower", "Hand", "Fingers", "Tips", "Thumb"))]


def her_bow(lady, down=0., twist=0.):
    """All of her above the belt: bowed ahead, and turned to her left."""
    axes = lady._axes()
    return her_turn(lady, HERS, lady.spot("Torso"), Matrix.Rotation(np.radians(twist), 3, axes @ V((0, 0, 1))) @ Matrix.Rotation(np.radians(-down), 3, axes @ V((1, 0, 0))))


def her_arm(lady, k, goal, pole=(0, .2, -1), flat=False):
    """k: 1 or -1, which of the Guard-lord's arms. Her hand to a place of the world; flat: and straight on, its fingers out."""
    chain = [f"{n}{k}" for n in ("Upper", "Lower", "Hand", "Fingers", "Tips", "Thumb")]
    goal, (p0, p1, p2) = V(goal), (lady.spot(b) for b in chain[:3])
    l1, l2, d = (p1 - p0).length, (p2 - p1).length, goal - p0
    far = max(abs(l1 - l2) * 1.01, min(d.length, (l1 + l2) * .999))
    d.normalize()
    q = lady._axes() @ V(pole)
    q = (q - d * q.dot(d)).normalized()
    c = (l1 * l1 + far * far - l2 * l2) / (2 * far)
    elbow, hand = p0 + d * c + q * max(0., l1 * l1 - c * c) ** .5, p0 + d * far
    her_turn(lady, chain, p0, (p1 - p0).rotation_difference(elbow - p0).to_matrix())
    her_turn(lady, chain[1:], lady.spot(chain[1]), (lady.spot(chain[2]) - lady.spot(chain[1])).rotation_difference(hand - lady.spot(chain[1])).to_matrix())
    if flat:
        for a, b in ((2, 3), (3, 4)):
            her_turn(lady, chain[a:] if a < 3 else chain[3:5], lady.spot(chain[a]), (lady.spot(chain[b]) - lady.spot(chain[a])).rotation_difference(d).to_matrix())
    return lady


@scene("SaltPans", "teaches", "Coast")
def she_teaches(p, s):
    """By the sea she shows the two of you how to hold a sword; it is a stick. The lost one sits on the wall and flies his kite."""
    from endings import sits
    from folk import aged, face_of
    m = V((-27.4, -426.6, 6.5))
    eye = m + V((.5, -5.6, 1.55))
    p.eye(s, eye, m + V((-.15, 0, 1.24)), 62)
    lit(s, "Coast", 58, 34, 1.05)
    on = Set(s, m, eye, m.z)
    lady = s.cast("Lady").clip("Guard", share=0.)
    crook = her_crook(s, lady, on(1.10, .66, 0), on.r, .74)
    dark_plumes(lady)
    lady.at(*on(.62, .55), size=.96).look(on(-.6, -.9))
    near, far = sorted((1, -1), key=lambda k: -(lady.spot(f"Hand{k}") - m).dot(on.r))
    her_arm(lady, near, on(1.05, .62, 1.18))
    g, b = small(s, 0, "calm", clip="Lunge", share=.18), small(s, 1, clip="Lunge", share=.18)
    put(g, on(-1.05, -.1), on(1, -.35)), put(b, on(.42, -.25), on(-2, -.45))
    cross = on(-.32, -.20, 1.02)
    sticks = []
    for f, k in ((g, 1), (b, -1)):
        grip = on(-.32 - .44 * k, -.20 - .05 * k, .66)
        way = (cross - grip).normalized()
        for side, back in (("_r", 0), ("_l", .10)):
            f.reach(side, grip - way * back - on.r * .05 * k, (.6 if side == "_r" else -.6, -.5, -1)).fingers(side, .9)
        sticks.append(stick(s, [grip - way * .18, grip + way * .84], .019, "a8744a"))
    her_arm(lady, far, b.spot("upperarm_r" if (b.spot("upperarm_r") - m).dot(on.d) > (b.spot("upperarm_l") - m).dot(on.d) else "upperarm_l") + V((0, 0, .10)))
    lady.turn("Head", (1, 0, 0), -14)
    a = aged(s, "boy", 0, 0, 0, "KiteMaker_Stand")
    sits(a, -30.15, -423.56, 7.16, .70, 196)
    a.nod(-10, 14, 8)
    a.reach("_l", a.spot("arm_l") + V((.20, -.16, .22)), (-.8, -.2, -.6)).fingers("_l", .9).reach("_r", a.spot("leg_r") + V((-.03, -.20, .09)), (.8, -.2, -.5)).fingers("_r", .3)
    face_of(s, a, "glad")
    top = V((-28.75, -421.6, 9.20))
    kites, low = his_kite(s, top, .50, 28)
    hand = a.spot("hand_l") + V((0, 0, .04))
    line = stick(s, [hand.lerp(top + on.d * .05, t) - V((0, 0, .5 * t * (1 - t))) for t in np.linspace(0, 1, 9)], .006, "f4ecd8")
    figs = [lady, crook, g, b, a, *sticks, *kites, line]
    p.back(figs, remembered_as, sky=sky(p, "c9a0ea", "4a37a0", "e6ccff", .6, .55, 12))
    p.glow("ecd8ff", (a.spot("chest"), .07, .28), come=(-.004, 0, 1.02))
    p.people([a], DEAR, come=(-.004, 0, 1.02), outer=1.3)
    p.people([*kites, line], KITE, come=(-.012, .012, 1.02), outer=1.1)
    p.people([lady], lambda q: ink.grade(q, expose=1.2, sat=.7, tint="e2ccff"), come=(.008, 0, 1.03))
    p.people([crook], golden, come=(.008, 0, 1.03))
    p.people([g, b], THEM, come=(0, 0, 1.035))
    p.people(sticks, THEM, come=(0, 0, 1.035))
    p.drift("mote", 40, "f0d8ff", .006, 6, come=(.05, -.05, 1.10))
    veil(p, 23, .10)


@scene("SaltPans", "pointed", "Room")
def she_pointed_too(p, s):
    """The night of the murder. She stands in the ring of guards and points at the two of you like all the others, and looks away."""
    from faces import bare
    from flight import point, royal
    from opening import fallen_king
    from scenes import slung, turned
    p.eye(s, (.55, -5.0, 1.50), (.10, .6, 1.24), 62)
    chamber(s, fire=.35)
    s.without("Room_Table", "Room_Candles")
    s.lamp((-.9, .2, 4.6), "ffe6c0", 300, .5)
    s.lamp((4.0, -3.4, 3.0), "b9b0ff", 190, .4)
    s.lamp((.5, -3.0, 2.3), "d8ccff", 60, .3)
    mid = V((-1.25, .35, 0))
    k = fallen_king(s)
    k.root.matrix_world.translation += V((-1.9, -.55, 0))
    bpy.context.view_layer.update()
    w = turned(s.cast("Sword"), (-1.75, -.55, .10), (.98, .14, .02), front=(0, 0, 1))
    you = []
    for i, x in ((0, -1.60), (1, -.86)):
        f = bare(s, bool(i), "shock").clip("Guard_Idle", share=.5 * i).at(x, .45 + .12 * i, 0).look((1.6, -3.4, 0), (4, -2)[i]).bow(-4).nod(-4)
        for side, q in (("_r", 1), ("_l", -1)):             # open hands: not us
            f.reach(side, f.spot("spine_03") + f._axes() @ V((.36 * q, .30, .06)), (.6 * q, -.3, -1)).palm(side, (.2 * q, .3, 1), (0, 1, .1)).fingers(side, .08)
        you.append(slung(s, f))
    q, ring = np.random.default_rng(6), []
    for x, y in ((-3.9, 1.2), (-3.2, 2.0), (-2.3, 2.6), (-1.3, 2.9), (-.2, 2.9), (.75, 2.7), (2.5, 1.9), (3.3, .9)):
        f = royal(s, spear=False).at(x, y, 0).look(mid, -14)
        ring.append(point(f, mid + V((q.uniform(-.2, .2), 0, 1.25 + q.uniform(-.1, .2)))))
    lady = s.cast("Lady").clip("Guard", share=0.)
    parted(lady, "Hook", keep=False)
    dark_plumes(lady)
    lady.at(1.55, -.75, 0).look(mid, 10)
    arm, rest = sorted((1, -1), key=lambda e: lady.spot(f"Hand{e}").y, reverse=True)
    her_bow(lady, 2, -16 if lady.spot("Upper1").y < lady.spot("Upper-1").y else 16)
    at = lady.spot(f"Upper{arm}")
    her_arm(lady, arm, at + (mid + V((0, 0, 1.45)) - at).normalized() * 2, (0, 0, -1), flat=True)
    her_arm(lady, rest, lady.spot(f"Upper{rest}") + V((.14, -.06, -.75)), (0, -1, 0), flat=True)
    lady.turn("Head", (0, 0, 1), 84).turn("Head", (1, 0, 0), -12)
    p.back([k, w, *you, *ring, lady], lambda q: ink.grade(remembered_as(q), expose=.80))
    p.people(ring, lambda q: ink.grade(remembered_as(q), expose=.92), come=(0, .006, 1.02), outer=1.3)
    p.glow("f0e0ff", (V((-1.25, .4, 1.1)), .16, .40), alpha=(.1, 1))
    p.people([k, w], lambda q: ink.grade(q, expose=.95, sat=.5, tint="c8a4ff"), come=(-.004, 0, 1.03))
    p.people(you, THEM, come=(-.004, 0, 1.03))
    p.people([lady], lambda q: ink.grade(q, expose=1.42, sat=.75, tint="e2ccff"), come=(.016, -.004, 1.05), outer=2.)
    veil(p, 24, .10)


def rowboat(s, at, way, long=3.5, wide=1.25, high=.50, wood=("7a5240", "8d6048", "6a4538")):
    """A small boat on the water, its bow along `way`. -> its parts, and where a place in it is (along, across, above the floor)"""
    way = V(way).normalized()
    side = V((way.y, -way.x, 0))
    spot = lambda t, a, h: V(at) + way * long / 2 * t + side * a + V((0, 0, h))
    half_ = lambda t: wide / 2 * max(0., 1 - abs(t) ** 2.6) ** .62 + .015
    rim = lambda t: high + .26 * abs(t) ** 2.4
    ts, parts = np.linspace(-1, 1, 25), []
    strakes = [(.52, -.10), (.84, .16), (.97, .36), (1., 1.)]           # share of the breadth, share of the height
    for k in (-1, 1):
        for i, ((w0, h0), (w1, h1)) in enumerate(zip(strakes, strakes[1:])):
            low, top = ([spot(t, half_(t) * w * k, h * rim(t) if h > 0 else h) for t in ts] for w, h in ((w0, h0), (w1, h1)))
            parts.append(ribbon(s, [(a + b) / 2 for a, b in zip(low, top)], [(b - a).length for a, b in zip(low, top)], [b - a for a, b in zip(low, top)], wood[i]))
        parts.append(stick(s, [spot(t, half_(t) * k, rim(t)) for t in ts], .035, "b98a5c"))
    parts.append(ribbon(s, [spot(t, 0, .05) for t in ts], [2 * half_(t) * .8 for t in ts], side, "5d3d34"))
    for t in (-.50, .44):                                   # where one sits
        parts.append(ribbon(s, [spot(t - .07, 0, .40), spot(t + .07, 0, .40)], 2 * half_(t) * .97, side, "a87a52"))
    return parts, lambda t, a=0., h=0.: spot(t, a, h)


AT_SEA = lambda a: ink.grade(remembered_as(a), expose=.72, sat=1.1)


def deep(p, far, much=.42, seed=4):
    """The sea is darker than the sky over it, with a few lines of light. far: a place at its end."""
    from scenes import clouds
    y = np.mgrid[0:p.h, 0:p.w][0].astype(F) / p.h
    at = p.on(far)[1]
    t = np.clip((y - at) / (1 - at), 0, 1)
    soft = np.clip((y - at) / .05, 0, 1)
    wave = clouds(p.w // 9 + 1, p.h, seed, .05)             # lying, as waves are
    wave = ink.resize(np.ascontiguousarray(wave.astype(F)), p.w, p.h, "triangle")
    a = soft * (much * (.55 + .45 * (1 - t)) + .55 * (wave - .5))
    p.painting(np.dstack([np.ones((p.h, p.w, 3), F) * ink.rgb("1d1050"), np.clip(a, 0, 1)]).astype(F), come=(0, 0, 1.05))


@scene("Greenwood", "lights", "Pans")
def the_lamp_on_the_kite(p, s):
    """Years later, a night on the sea. The Lantern Keeper ties a small lamp to the lost one's kite, like a father, and the ray draws its light round their boat."""
    from endings import sits
    from folk import aged, face_of
    from memories import small_lamp
    from endings import cut as cut_by
    from scenes import friend
    m = V((-7.6, -168., .1))
    eye = m + V((.5, 6.3, 2.35))
    p.eye(s, eye, m + V((.02, 0, 1.06)), 40)
    lit(s, "Pans", 62, 34, .8)
    on = Set(s, m, eye, m.z)
    boat, spot = rowboat(s, m, -on.r)
    f = friend(s, lantern=False).hide("LK_SmallLamp")       # it is the one he gives away
    a = aged(s, "boy", 0, 0, 0, "KiteMaker_Stand")
    yaw = np.degrees(np.arctan2(-on.r.x, on.r.y))           # looks to the right
    at = on(.16, -.06, 1.58)                                # the middle of the kite
    sits(f, *spot(.20, 0, .42), 1., yaw)
    sits(a, *spot(-.42, 0, .54), .78, yaw + 202)
    kites, low = his_kite(s, at, .40, -30, 20, tail=None)
    f.bow(12).nod(6, -8)
    f.reach("_r", low + V((0, 0, -.02)) - on.r * .10 - on.d * .05, (.4, -.3, -1)).fingers("_r", .6).reach("_l", low + V((0, 0, -.13)) - on.r * .09 + on.d * .06, (-.4, -.3, -1)).fingers("_l", .6)
    a.reach("_l", low + on.r * .07 - on.d * .05 + V((0, 0, -.16)), (-.5, -.2, -1)).fingers("_l", .6).reach("_r", at + on.r * .15 + on.d * .08 + V((0, 0, -.12)), (.5, -.2, -1)).fingers("_r", .6)
    a.nod(-4, 26)
    face_of(s, a, "glad")
    lamp = small_lamp(s, low - V((0, 0, .16)), 1.9, cord=True)
    here = low - V((0, 0, .16))
    s.lamp(here - on.d * .30, "ffc870", 30, .08, shadow=False)
    ray = s.cast("Ray").hide("MR_Crown")
    ray.at(*on(-.85, -1.75, -.10), size=.22).look(on(3.5, -2.3))
    up = (.80, .13)
    figs = [f, a, *kites, lamp, *boat]
    p.back([*figs, ray], AT_SEA)
    deep(p, on(0, 900, 0))
    p.glow("f4ecff", (up, .034, 1.6), (up, .029, 1.6), (up, .15, .5), come=(0, 0, 1.05))
    p.people([ray], lambda q: ink.grade(q, expose=1.3, sat=.6, tint="b8a8ff"), alpha=(.15, .62), land=False, outer=.8)
    p.glow("b9a0ff", (on(-.85, -1.75, 0), .15, .50), alpha=(.2, 1))
    way = [on(2.2 * np.cos(w), 1.75 * np.sin(w) - .1, .02) for w in np.linspace(4.05 - 5.3, 4.05, 60)]
    p.trail(way, "cdb2ff", .0052, steps=4, when=(.08, .62), strength=.9)
    p.people(boat, lambda q: ink.grade(q, expose=1.05, sat=.55, tint="c8a8ff"), come=(0, 0, 1.03))
    cut_by(p, [f], [*boat, *kites, *a.objects], lambda q: ink.grade(q, expose=1.25, sat=.75, tint="e4ccff"), come=(0, 0, 1.03))
    cut_by(p, [a], [*boat, *kites], DEAR, come=(0, 0, 1.03), outer=1.5)
    p.people(kites, KITE, come=(0, 0, 1.03), outer=1.4)
    p.people([lamp], lambda q: ink.grade(q, expose=1.1), come=(0, 0, 1.03), outer=1.2)
    p.glow("ffc060", (here, .15, .55), (here, .045, .85), alpha=(.25, 1), come=(0, 0, 1.03))
    p.drift("mote", 30, "f0d8ff", .005, 6, come=(.03, -.05, 1.10))
    veil(p, 25, .07)


@scene("Greenwood", "flies", "Pans")
def the_kite_over_the_sea(p, s):
    """The kite flies with its lamp over the dark sea. The two look after it, and his arm lies round the lost one's shoulder."""
    from folk import aged
    from memories import small_lamp
    from scenes import friend
    m = V((-4.9, -114.9, .84))
    eye = m + V((.2, 4.6, 1.15))
    p.eye(s, eye, m + V((.15, 0, 1.62)), 52)
    s.without("SP_Far", "SP_Land.0")
    lit(s, "Pans", 62, 34, .8)
    on = Set(s, m, eye, m.z)
    f = friend(s, lantern=False)
    f.at(*on(-.62, 0)).look(on(.5, 9))
    a = aged(s, "boy", 0, 0, 0, "KiteMaker_Stand", size=1.06)
    put(a, on(-.02, .04), on(.9, 9))
    f.reach("_r", a.spot("arm_r") - on.r * .02 - on.d * .07 + V((0, 0, .05)), (.5, -.6, -1)).fingers("_r", .25)
    f.nod(-14, -8), a.nod(-20, -6)
    top = on(1.55, 2.6, 2.85)
    kites, low = his_kite(s, top, .50, 26)
    a.reach("_r", a.spot("arm_r") + on.r * .22 + on.d * .16 + V((0, 0, .24)), (.7, -.1, -.6)).fingers("_r", .9)
    hand = a.spot("hand_r") + V((0, 0, .04))
    line = stick(s, [hand.lerp(top, t) - V((0, 0, .5 * t * (1 - t))) for t in np.linspace(0, 1, 9)], .005, "f4ecd8")
    here = low - V((0, 0, .12))
    lamp = small_lamp(s, here, 1.9, cord=True)
    p.back([f, a, *kites, lamp, line], AT_SEA)
    p.glow("f4ecff", ((.18, .20), .032, 1.6), ((.18, .20), .027, 1.6), ((.18, .20), .14, .5), come=(0, 0, 1.05))
    p.glow("ffc060", (V((here.x, here.y - 9, .1)), .05, .5), (V((here.x, here.y - 5, .1)), .07, .4), alpha=(.2, 1), come=(0, 0, 1.05))
    p.people([f], lambda q: ink.grade(q, expose=1.2, sat=.7, tint="d8c0ff"), come=(-.006, 0, 1.03))
    p.people([a], DEAR, come=(-.006, 0, 1.03))
    p.people([*kites, line], KITE, come=(.02, .03, 1.03), outer=1.2)
    p.people([lamp], come=(.02, .03, 1.03), outer=1.)
    p.glow("ffc060", (here, .13, .6), (here, .04, .9), alpha=(.35, 1), come=(.02, .03, 1.03))
    veil(p, 26, .09)


# ---- what the stag remembers: how it began --------------------------------------------------------------------------------
from memories import the_plea  # noqa: E402
scene("Highmarch", "pleads", "Room")(the_plea)              # the friend begs, and the king has turned away: as it was drawn before, now the end of the page


def rings_of(p, at, count=3, first=.05, step=.045, strength=.8, colour="ffe2a0", when=(.1, .8), come=(0, 0, 1.03)):
    """Sound, to be seen: one circle after the other round a place. first, step: shares of the panel's width."""
    x, y = p.on(at)
    yy, xx = np.mgrid[0:p.h, 0:p.w].astype(F)
    d = np.hypot(xx - x * p.w, yy - y * p.h) / p.w * p.rest
    for k in range(count):
        r = first + step * k
        a = np.exp(-((d - r) / .0032) ** 2) + .35 * np.exp(-((d - r) / .010) ** 2)
        t = when[0] + (when[1] - when[0]) * k / count
        p.painting(np.dstack([np.ones((p.h, p.w, 3), F) * ink.rgb(colour), np.clip(a * strength * (1 - .22 * k), 0, 1)]).astype(F), add=True, when=(t, t + .12), come=come)


@scene("Highmarch", "rings", "Valley")
def the_bell_rings(p, s):
    """No wind, no hand: a bell on its antler rings by itself. Far below in the valley the first violet roots come out of the ground."""
    p.eye(s, (-9.5, -26.9, 13.75), (-11.7, -52.0, 13.1), 50)
    lit(s, "Valley", 40, 34, 1.)
    s.without("LV_Glow", "LV_Kite")
    x, y = -11.25, -33.2
    d = s.cast("Stag").clip("Idle", share=0.)
    parted(d, *[n for n in BELLS if n != "bell_l3"], keep=False)
    rest = d.rig.matrix_world @ d.rig.data.bones["bell_l3"].head_local
    bell = parted(d, "bell_l3")
    d.at(x, y, 12.0, size=.66).look((-3.0, -46, 0), 0)
    d.turn("neck", (0, 0, 1), -12)
    at = d.spot("bell_l3")                                  # on the side to the valley; larger than it is, for it is what the picture is about
    bell.matrix_world = Matrix.Translation(at) @ Matrix.Rotation(np.radians(24), 4, "Y") @ Matrix.Scale(1.7, 4) @ Matrix.Translation(-rest)
    bpy.context.view_layer.update()
    roots, spots = [], []
    for i, (x0, y0, wide, tall, r) in enumerate(((-6.5, -64, 6, 7.5, .55), (-9.0, -74, -9, 9.0, .75), (1.0, -80, -8, 11.0, .85), (-20.5, -78, 7, 10.0, .75))):
        a, b = V((x0, y0, max(6, s.ground(x0, y0)))), V((x0 + wide, y0 + 1, max(6, s.ground(x0 + wide, y0 + 1))))
        roots += thorns(s, [a - V((0, 0, 1)), a + V((wide * .04, 0, tall * .6)), a.lerp(b, .4) + V((0, 0, tall)), a.lerp(b, .8) + V((0, 0, tall * .62))], r, 20 + i)
        spots.append((V((a.x, a.y, 11.5 + tall * .35)), .07, .8))
    p.back([d, bell, *roots], lambda q: ink.grade(remembered_as(q), expose=.95))
    p.people(roots, lambda q: ink.grade(q, expose=.95), come=(0, -.03, 1.03), when=(.34, .62))
    p.glow("a24dff", *spots, when=(.30, .62))
    p.people([d], lambda q: ink.grade(q, expose=1.15, sat=.6, tint="dcc4ff"), come=(.010, 0, 1.03))
    p.people([bell], golden, come=(.010, 0, 1.03))
    p.glow(GOLD, (at - V((0, 0, .1)), .07, .8), alpha=(.2, 1), come=(.010, 0, 1.03))
    rings_of(p, at - V((0, 0, .1)))
    veil(p, 27, .10)


@scene("Highmarch", "runs", "Valley")
def they_run(p, s):
    """Everybody runs from the fields. One stands still and looks, his kite under his arm."""
    from endings import runs
    from folk import aged, child, face_of
    x, y = -9.3, -31.4
    z = s.ground(x, y)
    p.eye(s, (-9.9, -26.6, z + 1.5), (-8.9, -33.0, z + 1.18), 56)
    lit(s, "Valley", 120, 30, .85)
    s.without("LV_Glow", "LV_Kite")
    g = s.ground
    a = aged(s, "boy", 0, 0, 0, "KiteMaker_Stand", size=1.1)
    a.size = .77
    put(a, (x + .10, y + .2, g(x + .1, y + .2)), (x + 2.6, y - 4, 0))
    a.nod(-4, 20)
    hold = a.spot("arm_l") + V((.02, .22, -.34))
    a.reach("_l", hold + V((.0, .06, -.02)), (-.8, .1, -1)).fingers("_l", .6)
    face_of(s, a, "calm")
    kites, low = his_kite(s, hold + V((.06, .10, -.10)), .30, 62, 10)
    folk = []
    for n, dx, dy in (("Customer", 1.55, -.35), ("Salter", -1.55, -1.2), ("Porter", 2.75, -1.5)):
        f = s.cast(n).clip(STANDS[n], share=.5).hide("Prop").at(x + dx, y + dy, g(x + dx, y + dy)).look((x - 2.5 + dx * .9, y + 6, 0))
        runs(f, .8 if dx > 0 else -.8)
        folk.append(f)
    c = child(s, 1, 0, 0, 0)
    c.size = .66
    put(c, (x - 2.35, y - .5, g(x - 2.3, y - .5)), (x - 5, y + 5, 0))
    runs(c, .8)
    for f, k in ((*((f, 1) for f in folk), (c, 1))):
        f.reach("_r", f.spot("upperarm_r") + f._axes() @ V((.16, .34, -.10)) * f.root.matrix_world.to_scale().x, (.6, -.6, -1)).fingers("_r", .6)
        f.reach("_l", f.spot("upperarm_l") + f._axes() @ V((-.18, -.20, -.30)) * f.root.matrix_world.to_scale().x, (-.6, -.8, -.4)).fingers("_l", .6)
    roots = []
    for i, (w, r) in enumerate((
            (((9, -47, 4), (6.5, -44, 14), (1.5, -41, 17.0), (-3.5, -38, 14.8)), .50), (((-19, -46, 8), (-17.0, -44, 16), (-14.0, -42, 18.0), (-11.0, -40, 15.6)), .46),
            ([(x + 1.0, y - 5.5, z - .3), (x + .6, y - 5.0, z + 1.5), (x - .3, y - 4.6, z + 1.9), (x - 1.1, y - 4.4, z + 1.0)], .15), ([(x + 4.6, y - 5.2, z - .3), (x + 4.0, y - 4.6, z + 1.9), (x + 2.9, y - 4.2, z + 2.2), (x + 2.0, y - 4.0, z + 1.1)], .17))):
        roots += thorns(s, w, r, 60 + i)
    figs = [a, *kites, *folk, c, *roots]
    p.back(figs, lambda q: ink.grade(remembered_as(q), expose=.80))
    p.glow("9a4dff", ((x + 1.0, y - 5, z + 1.4), .26, .62), ((-14, -42, 16), .16, .5), alpha=(.25, 1))
    p.people(roots, lambda q: ink.grade(q, expose=.90), come=(0, -.02, 1.03))
    p.people([*folk, c], lambda q: ink.grade(q, expose=1.12, sat=.45, tint="c8a4ff"), come=(-.030, 0, 1.04))
    p.glow("ecd8ff", (a.spot("chest"), .10, .40), alpha=(.3, 1), come=(0, 0, 1.03))
    p.people([a], DEAR, come=(0, 0, 1.03))
    p.people(kites, KITE, come=(0, 0, 1.03), outer=1.3)
    p.drift("splinter", 24, "d7a6ff", .010, 5, come=(-.04, -.03, 1.08))
    veil(p, 28, .09)


# ---- they come to themselves --------------------------------------------------------------------------------------------
# What the violet made of them, and how they are. Both are drawn one over the other, and the second comes while one looks.
HELD = lambda q: ink.grade(q, expose=.84, sat=.42, contrast=1.16, tint="a274ff", dark="1c0a4a", light="c9a8ff", tone=.35)
FREE = lambda q: ink.grade(q, expose=1.10, sat=1.05, tint="fff4e2")


def itself(p, figs, come=(0, 0, 1.03), when=(.28, .74), change=None, held=HELD, free=FREE, **how):
    """Whoever was beaten, in the violet first and then in their own colours. change: done to them between the two (eyes, lights)."""
    p.people(figs, held, come=come, **how)
    if change:
        change()
    p.people(figs, free, come=come, when=when, **how)


def pool(s, at, r, ways, seed=1, z=None, colour="7d3be6", wide=.16):
    """Violet that runs out over the floor like water: a pool, and where it runs to. ways: for each stream the places it runs through (x, y). -> pool, streams"""
    q, at = np.random.default_rng(seed), V(at)
    high = lambda x, y: (s.ground(x, y) if z is None else z) + .025
    line = [at + V((np.cos(a), np.sin(a), 0)) * r * (1 + .16 * np.sin(3 * a + seed) + .10 * np.sin(7 * a) + q.uniform(-.04, .04)) for a in np.linspace(0, 2 * np.pi, 49)[:-1]]
    flat = high(at.x, at.y)
    lake = sheet(s, "Pool", colour, [(c.x, c.y, flat) for c in line], .9)
    streams = []
    for w in ways:
        c = curve([(x, y, high(x, y)) for x, y in w], 8)
        across = [V((-(b - a).y, (b - a).x, 0)) for a, b in zip(c, c[1:])]
        o = ribbon(s, c, [wide * (1.25 - .75 * i / len(c)) for i in range(len(c))], [*across, across[-1]], colour)
        from stagekit import toon
        toon(o.data.materials[0], s.look, lin(colour), glow=.9)
        streams.append(o)
    return [lake], streams


def by_day(p):
    return sky(p, "ffe9cc", "86b4ee", "ffffff", .6, .62, 6)


@scene("WarFront", "rests", "MillDay")
def the_hare_rests(p, s):
    """The hare sits down, tired. The violet runs out of it like water, and under it its stone is pale and warm."""
    from scenes import guard
    m = V((-.6, .2, 0))
    m.z = s.ground(m.x, m.y)
    eye = m + V((2.9, 5.6, 1.45))
    p.eye(s, eye, m + V((-.05, 0, 1.14)), 45)
    lit(s, "MillDay", 46, 40, 1.05)
    s.without("MC_LowWall")
    on = Set(s, m, eye, m.z)
    h = s.cast("Hare").clip("Idle", share=0.)
    h.at(*on(.70, .35), size=.92).look(on(-1.6, -4.2))
    there = h.root.matrix_world.copy()                      # it sits on its haunches: all of it leans back, and the four paws stay where they belong
    h.root.matrix_world = there @ Matrix.Translation((0, 0, .10)) @ Matrix.Rotation(np.radians(34), 4, "X")
    bpy.context.view_layer.update()
    for side, u in (("L", -1), ("R", 1)):
        for leg, y in (("Fore", .78), ("Hind", -.05)):
            k = np.sign(h.root.matrix_world.to_3x3().col[0].dot(h.spot(f"{leg}{side}") - h.spot("Body")))
            limb(h, f"{leg}{side}", f"{leg}Shin{side}", f"{leg}Paw{side}", there @ V(((.34 if leg == "Fore" else .62) * k, y, .22)), (0, .6, .4) if leg == "Hind" else (0, -.5, .2))
            way = V((there.to_3x3() @ V((0, 0, 1)))).normalized()
            h.aim(f"{leg}Paw{side}", f"{leg}Shin{side}", way, own=False)
    h.turn("Head", (1, 0, 0), -52)
    h.turn("EarR", (1, 0, 0), 24).turn("EarL", (1, 0, 0), 38)
    a = guard(s).clip("Guard_Idle", share=.2)
    a.at(*on(-1.75, -.75)).look(on(.7, .0)).nod(6)
    b = guard(s, True).clip("Guard_Idle", share=.6)
    b.at(*on(-1.45, .75)).look(on(.7, .0)).nod(6)
    flat = lambda *q: [tuple(on(u, d).xy) for u, d in q]
    lake, streams = pool(s, on(.45, -.15), 1.35, [flat((.0, -.9), (-.5, -1.7), (-.25, -2.4), (-.7, -3.4)), flat((.9, -1.0), (1.25, -1.7), (1.05, -2.3), (1.5, -3.4)), flat((1.5, -.5), (2.1, -.9), (2.5, -.7), (3.3, -1.3)), flat((-.6, .4), (-1.0, .2), (-1.0, .9), (-1.9, 1.9))], z=m.z)
    p.back([h, a, b, *lake, *streams], sky=by_day(p))
    p.people(lake, alpha=(.9, .10), land=False, outer=0, inner=0)
    p.people(streams, land=False, outer=0, inner=0, when=(.06, .46), alpha=(.2, .85))
    p.glow("9a5cff", (on(.4, -.2, .2), .26, .55), alpha=(1, .1))
    itself(p, [h], change=lambda: gold_eyes(h))
    p.glow("ffdf9a", (on(.6, .1, 1.1), .28, .30), when=(.5, .9))
    p.people([a, b], come=(-.020, 0, 1.04))
    p.drift("petal", 26, "f6c4dc", .011, 5, come=(.05, -.05, 1.12))


@scene("WarFront", "gives", "MillDay")
def the_hare_gives(p, s):
    """In its open paw lies the point of the crown, and it holds it out to you two."""
    from scenes import guard, slung
    m = V((-.6, .2, 0))
    m.z = s.ground(m.x, m.y)
    eye = m + V((1.1, 5.0, 1.15))
    p.eye(s, eye, m + V((0, 0, 1.18)), 44)
    lit(s, "MillDay", 40, 40, 1.05)
    s.without("MC_LowWall", "MC_Wheel")
    on = Set(s, m, eye, m.z)
    h = the_hare(s, "Defeat", .45)
    h.at(*on(2.05, .35), size=.92).look(on(-3, -1.2)).turn("EarR", (1, 0, 0), 12).turn("EarL", (1, 0, 0), 26)
    at = on(.10, -.25, 1.06)
    near = min("LR", key=lambda q: (h.spot(f"Fore{q}") - on.m).dot(on.d))
    limb(h, f"Fore{near}", f"ForeShin{near}", f"ForePaw{near}", at + on.r * .30 - V((0, 0, .22)), (0, -.3, -1))
    h.aim(f"ForePaw{near}", f"ForeShin{near}", h.spot(f"ForeShin{near}") - h.spot(f"ForePaw{near}"), own=False)
    a, b = slung(s, guard(s, sword=False).clip("Guard_Idle", share=.2).at(*on(-1.02, .12)).look(on(1.6, -1.2)).bow(8).nod(8)), slung(s, guard(s, True, sword=False).clip("Guard_Idle", share=.6).at(*on(-1.78, .62)).look(on(1.6, -1.0)).nod(4))
    a.reach("_l", at - on.r * .30 - V((0, 0, .06)), (-.4, 0, -1)).palm("_l", (1, 0, .1), (0, .2, 1)).fingers("_l", .12)
    c = shard(s, 1, at + V((0, 0, .16)), 2.3)
    p.back([h, a, b], sky=by_day(p))
    p.people([b], come=(-.014, 0, 1.03))
    p.people([h], FREE, come=(.014, 0, 1.03))
    p.people([a], come=(-.010, 0, 1.03))
    shine(p, [c], at + V((0, 0, .16)), .11, .6)
    p.drift("petal", 18, "f6c4dc", .012, 8, come=(.05, -.05, 1.12))


@scene("WarFront", "turns", "MillDay")
def the_wheel_turns(p, s):
    """The mill wheel has stood still for a hundred years. Water falls on it, and it turns."""
    m = V((-9.2, -5.4, 2.0))
    p.eye(s, (-.6, -4.0, 1.75), m + V((.2, -.45, .25)), 48)
    lit(s, "MillDay", -40, 42, 1.05)
    s.without("MC_LowWall")
    wheel = [o for o in s.land if o.name.startswith("MC_Wheel")]
    was = [o.matrix_world.copy() for o in wheel]
    water = []
    for k in range(4):                                      # out of a trough onto its rim, and down beside it
        x = -.35 + .32 * k
        way = curve([m + V((x, -4.7, 2.78)), m + V((x, -3.5, 2.74)), m + V((x, -2.9, 2.35)), m + V((x, -2.66 - .05 * (k % 2), 1.3)), m + V((x, -3.0, .1)), m + V((x, -2.95, -1.7))], 8)
        water.append(stick(s, way, .17, ("bfeaf6", "9adcf0", "d8f6fc", "aee4f4")[k], r1=.21, glow=.95))
    wood = [box(s, m + V((.13, -4.35, 2.52)), (1.7, 1.9, .10), "8a5a40"), *(box(s, m + V((.13 + .85 * q, -4.35, 2.72)), (.10, 1.9, .42), "9a6a4a") for q in (-1, 1)), *(stick(s, [m + V((.13 + .7 * q, -4.2, -2.)), m + V((.13 + .7 * q, -4.2, 2.5))], .09, "6b4334") for q in (-1, 1))]
    shown = []
    for k in range(5):
        for o, w in zip(wheel, was):
            hub = w.translation
            axle = (w.to_3x3() @ V((1, 0, 0))).normalized()
            o.matrix_world = Matrix.Translation(hub) @ Matrix.Rotation(np.radians(-11 * k), 4, axle) @ Matrix.Translation(-hub) @ w
        bpy.context.view_layer.update()
        shown.append(finish(s.shoot(p.w, p.h), **p.finely(dict(bg=None, brush=3.2, outer=1.1, inner=.6, far=45, haze=getattr(s, "haze", None)))))
    for o, w in zip(wheel, was):
        o.matrix_world = w
    heaven = by_day(p)
    for k, a in enumerate(shown):
        p.painting(ink.grade(ink.over(heaven, a), expose=1.06, sat=1.08), come=(0, 0, 1.04), when=None if not k else (.10 + .17 * k, .15 + .17 * k))
    p.drift("mote", 40, "e8fbff", .008, 4, come=(.02, .05, 1.06))
    p.drift("petal", 18, "f6c4dc", .011, 6, come=(.05, -.05, 1.12))


def wood_light(p):
    return sky(p, "f4f0c8", "a9cfe0", "ffffff", .6, .55, 4)


@scene("Highmarch", "stills", "Wood")
def the_bell_is_still(p, s):
    """One of you takes the swinging bell at its antler between both hands, until it is still; and the thorns let go of the stag."""
    from scenes import guard, slung
    m = V((-1.2, -22.6, 0))
    m.z = s.ground(m.x, m.y)
    eye = m + V((3.2, -5.2, 1.35))
    p.eye(s, eye, m + V((-.14, .08, 1.50)), 39)
    lit(s, "Wood", 46, 38, 1.05)
    on = Set(s, m, eye, m.z)
    d = s.cast("Stag").clip("Scrape", share=.5)
    d.at(*on(1.0, .15), size=.86).look(on(-3, -.9))
    hangs = min(("bell_l1", "bell_r1"), key=lambda q: (d.spot(q) - on.m).dot(on.d))              # the one on our side
    rest = d.rig.data.bones[hangs].head_local.copy()
    bell = parted(d, hangs)
    a = slung(s, guard(s, sword=False).clip("Guard_Idle", share=.2).at(*on(-.78, -.25)).look(on(1.5, -.35)))
    at = a.spot("spine_03") + on.r * .44 - on.d * .05
    d.root.matrix_world = Matrix.Translation(V((*(at - d.spot(hangs)).xy, 0))) @ d.root.matrix_world      # the antler to where his hands are
    bpy.context.view_layer.update()
    tine = d.spot(hangs)
    bell.parent = None
    bell.matrix_world = Matrix.Translation(tine) @ Matrix.Scale(1.45, 4) @ Matrix.Translation(-rest)
    bpy.context.view_layer.update()
    low = [bell.matrix_world @ V(q) for q in bell.bound_box]
    mid = sum(low, V((0, 0, 0))) / 8
    wide = max((q - mid).xy.length for q in low) * .72
    for side, q in (("_r", -1), ("_l", 1)):
        a.reach(side, mid + on.d * q * wide - on.r * .05 - V((0, 0, .03)), (.5 if side == "_r" else -.5, -.2, -1)).palm(side, tuple(on.r + V((0, 0, .35))), tuple(-on.d * q), own=False).fingers(side, .30)
    a.nod(6)
    b = guard(s, True).clip("Guard_Idle", share=.6).at(*on(-1.68, -.12)).look(on(1.2, .1)).nod(-4)
    legs = [d.spot(f"leg_{q}_c") for q in ("fl", "fr", "bl", "br")]
    near, far = [], []
    for i, q in enumerate(legs):                            # round its legs
        w = np.linspace(.9 * i, .9 * i + 7.5, 9)
        near += thorns(s, [q + V((np.cos(t) * r, np.sin(t) * r, h)) for t, r, h in zip(w, np.r_[.9, .45, np.linspace(.17, .13, 7)], np.r_[-.25, .05, np.linspace(.15, .85, 7)])], .045, 30 + i)
    for i, (u, v, hi, side) in enumerate(((.2, 1.9, 2.3, 1), (2.6, 1.5, 2.9, -1), (2.9, -.5, 1.7, -1))):
        far += thorns(s, [on(u, v, -.3), on(u + .15 * side, v, hi * .7), on(u + .8 * side, v - .1, hi), on(u + 1.5 * side, v - .2, hi * .62)], .11, 40 + i)
    figs = [a, b, d, bell, *near, *far]
    p.back(figs, sky=wood_light(p), without=[*near, *far])
    p.people(far, lambda q: ink.grade(q, expose=.95), alpha=(1, 0), end=(.05, -.10, 1.), come=(0, 0, 1.03))
    p.people([b], come=(-.010, 0, 1.03))
    itself(p, [d], come=(.006, 0, 1.03))
    p.people(near, lambda q: ink.grade(q, expose=.95), alpha=(1, 0), end=(.02, -.16, 1.), come=(.006, 0, 1.03))
    p.people([bell], golden, come=(0, 0, 1.03))
    p.people([a], come=(0, 0, 1.03))
    for k in range(3):                                      # its last sound
        x, y = p.on(mid)
        yy, xx = np.mgrid[0:p.h, 0:p.w].astype(F)
        q = np.hypot(xx - x * p.w, yy - y * p.h) / p.w * p.rest - (.12 + .075 * k)
        ring = np.exp(-(q / .0042) ** 2) + .35 * np.exp(-(q / .013) ** 2)
        p.painting(np.dstack([np.ones((p.h, p.w, 3), F) * ink.rgb("fff0b8"), np.clip(ring * (.9 - .22 * k), 0, 1)]).astype(F), add=True, alpha=(1, 0), come=(0, 0, 1.03), end=(0, 0, 1.))
    p.glow(GOLD, (mid, .13, .5), alpha=(.3, 1), come=(0, 0, 1.03))
    p.drift("mote", 26, "ffe2a8", .007, 6, come=(.03, -.06, 1.10))


@scene("Highmarch", "gives", "Wood")
def the_stag_bows(p, s):
    """It lays its head down before the two of you. Between its hooves lies the point of the crown."""
    from scenes import guard, slung
    m = V((-1.2, -22.6, 0))
    m.z = s.ground(m.x, m.y)
    eye = m + V((1.6, -5.6, 1.05))
    p.eye(s, eye, m + V((.1, 0, .98)), 52)
    lit(s, "Wood", 46, 38, 1.05)
    on = Set(s, m, eye, m.z)
    d = s.cast("Stag").clip("Kneel", share=.5)
    d.at(*on(1.55, .35), size=.86).look(on(-3, -.75))
    a = slung(s, guard(s, sword=False).clip("Guard_Idle", share=.2).at(*on(-1.45, -.15)).look(on(1.5, -.9)).bow(16).nod(14))
    b = slung(s, guard(s, True, sword=False).clip("Guard_Idle", share=.6).at(*on(-2.25, .45)).look(on(1.5, -.6)).bow(8).nod(12))
    at = on(-.42, -.42, .36)
    c = shard(s, 4, at, 2.2, 6)
    figs = [a, b, d]
    p.back(figs, sky=wood_light(p))
    p.people([b], come=(-.012, 0, 1.03))
    p.people([d], FREE, come=(.012, 0, 1.03))
    p.people([a], come=(-.008, 0, 1.03))
    shine(p, [c], at, .10, .6)
    p.drift("mote", 26, "ffe2a8", .006, 7, come=(.03, -.06, 1.10))


@scene("Highmarch", "grows", "Wood")
def it_grows(p, s):
    """Where the thorns stood, something green comes up."""
    from green import grass
    from scenes import guard
    m = V((-1.2, -22.6, 0))
    m.z = s.ground(m.x, m.y)
    eye = m + V((.7, -2.3, .62))
    p.eye(s, eye, m + V((0, 0, .30)), 46)
    lit(s, "Wood", 46, 38, 1.1)
    on = Set(s, m, eye, m.z)
    a, b = guard(s).clip("Guard_Idle", share=.2).at(*on(-1.15, 1.35)).look(on(.4, .2)), guard(s, True).clip("Guard_Idle", share=.6).at(*on(1.35, 1.6)).look(on(.2, .2))
    dead = []
    for i, (u, v, side) in enumerate(((-.55, .15, 1), (.35, .45, -1), (.75, -.1, -1))):
        dead += thorns(s, [on(u, v, -.1), on(u + .05 * side, v, .30), on(u + .28 * side, v, .46), on(u + .52 * side, v - .05, .18)], .050, 50 + i)
    q = np.random.default_rng(3)
    steps = []
    for k in range(3):
        sprouts = []
        for i in range(9 + 5 * k):
            u, v = q.uniform(-1.05, 1.05), q.uniform(-.35, .75)
            foot, tall = on(u, v, 0), q.uniform(.10, .20) + .06 * k
            lean = V((q.uniform(-.3, .3), q.uniform(-.3, .3), 1))
            tip = foot + lean * tall
            sprouts.append(stick(s, [foot - V((0, 0, .03)), foot.lerp(tip, .5) + V((.01, 0, 0)), tip], .0075, "5f9f3e", r1=.005))
            for j in (-1, 1):                               # two leaves each
                w = (on.r * j + V((0, 0, .7)) + on.d * q.uniform(-.4, .4)).normalized()
                l = .055 + .02 * k
                sprouts.append(ribbon(s, [tip, tip + w * l * .5, tip + w * l, tip + w * l * 1.5], [.012, l * .62, l * .5, .002], on.d.cross(w), ("7cc04a", "98d45e", "6aae3c")[i % 3]))
            if k and i % 3 == 0:
                for t in np.linspace(0, 6.283, 6)[:-1]:
                    sprouts.append(ball(s, tip + V((0, 0, .04)) + (on.r * np.cos(t) + V((0, 0, 1)) * np.sin(t)) * .026, (.019, .012, .019), ("fff4fa", "ffd9ec", "fff0c8")[i % 3], detail=1))
                sprouts.append(ball(s, tip + V((0, 0, .04)) - on.d * .012, .013, "f5c04a", detail=1))
        steps.append(sprouts)
    p.back([a, b, *dead, *(o for g in steps for o in g)], sky=wood_light(p), without=[o for g in steps for o in g] + dead, far=6)
    p.people([a, b], lambda q: ink.grade(q, expose=1.0, sat=.95), come=(0, 0, 1.02))
    p.people(dead, lambda q: ink.grade(q, expose=.9), alpha=(1, 0), end=(0, -.06, 1.), come=(0, 0, 1.02))
    for k, g in enumerate(steps):
        p.people(g, lambda q: ink.grade(q, expose=1.1, sat=1.12), come=(0, -.05, .97), when=(.10 + .22 * k, .34 + .22 * k), outer=1.3, inner=.6)
    p.glow("e8ffb0", (on(0, .2, .3), .34, .35), alpha=(0, 1))
    p.drift("mote", 30, "fff2b0", .008, 6, come=(.02, -.08, 1.08), add=True)


# the sea gives the ray back to itself
NIGHTLESS = lambda q: ink.grade(q, expose=1.08, sat=1.1, tint="fff2e6")
SHEEN = lambda p: sky(p, "ffe9d6", "9cc4f0", "ffffff", .62, .55, 8)


def adrift(s, at, size, to, low=-.05, droop=0., tip=0., lean=0.):
    """The ray at rest in the water. low: how far its middle lies under it; droop: how far its wings hang."""
    r = s.cast("Ray")
    parted(r, "crown", keep=False)                          # the point of the crown that floated over it is not in it any more
    r.at(at.x, at.y, at.z + low, size=size, tip=tip, lean=lean).look(to)
    for side, q in (("l", 1), ("r", -1)):
        for k in (2, 3, 4):
            r.turn(f"wing_{side}{k}", (0, 1, 0), droop * q * (.6 + .3 * k))
    return r


def ripple(p, on, mid, r, colour="ffffff", strength=.5, when=(0, .1), width=.0024, steps=1):
    """Light on the water before somebody who stands in it. r: how far to the right and into the picture."""
    p.trail([mid + on.r * r[0] * np.cos(w) + on.d * r[1] * np.sin(w) for w in np.linspace(np.pi * .95, np.pi * 2.05, 40)], colour, width, steps=steps, when=when, strength=strength, comet=False)


@scene("Greenwood", "sinks", "Pans")
def the_ray_sinks(p, s):
    """The ray lies in the shallow water and its light flickers. The violet goes out of it."""
    from scenes import guard
    m = V((-5.5, -124.5, .1))
    eye = m + V((1.2, 8.6, 2.5))
    p.eye(s, eye, m + V((0, 0, .72)), 58)
    lit(s, "Pans", 58, 36, 1.05)
    on = Set(s, m, eye, m.z)
    r = adrift(s, on(1.1, .2), .50, on(-3.2, -2.6), low=-.36, droop=-9, lean=-4)
    a = guard(s).clip("Guard_Idle", share=.2)
    a.at(*on(-2.35, -.35, -.22)).look(on(.6, -.3)).nod(10)
    b = guard(s, True).clip("Guard_Idle", share=.6)
    b.at(*on(-3.15, .5, -.22)).look(on(.6, 0)).nod(10)
    p.back([r, a, b], sky=SHEEN(p))
    p.glow("9a5cff", (on(1.1, .2, .2), .30, .55), alpha=(1, 0))
    itself(p, [r], when=(.34, .74))
    core = on(1.1, .1, .45)
    for t in (.06, .20, .36, .58):                          # its light, now there and now not
        p.glow("d8c8ff", (core, .10, .22), (r.spot("tail_4"), .04, .2), when=(t, t + .05), alpha=(.9, .2))
    p.people([b], come=(-.012, 0, 1.03))
    p.people([a], come=(-.016, 0, 1.03))
    p.drift("mote", 26, "efe6ff", .006, 5, come=(.02, -.04, 1.08))


@scene("Greenwood", "carries", "Pans")
def they_push_it_out(p, s):
    """The two of you push it out into the deep water together."""
    from endings import cut as cut_by
    from scenes import guard, slung
    m = V((-5.5, -127.5, .1))
    eye = m + V((2.2, -6.2, 2.0))
    p.eye(s, eye, m + V((.55, 0, .74)), 52)
    lit(s, "Pans", 130, 38, 1.05)
    on = Set(s, m, eye, m.z)
    r = adrift(s, on(.95, -.1), .46, on(.95 + 8.1, -6.0), low=-.34, droop=-7)
    to, out = (on.r * .81 - on.d * .59), (on.r * .59 + on.d * .81)
    back = on(.95, -.1) - to * 1.42
    you = []
    for i, k in ((0, -1), (1, 1)):
        foot = back - to * .62 + out * .56 * k
        f = slung(s, guard(s, bool(i), sword=False).clip("Walk_Loop", share=.25 + .5 * i))
        f.at(foot.x, foot.y, m.z - .60).look(foot + to * 5).bow(26).nod(-24, -14)
        for h, q in (("_r", 1), ("_l", -1)):                # both hands on its back
            f.reach(h, back + out * (.56 * k - .17 * q) + to * .02 + V((0, 0, .44)), (.6 * q, -.2, -.4)).palm(h, (0, 1, -.2), (0, .2, 1)).fingers(h, .12)
        you.append(f)
    sea = sheet(s, "Sea", "a0a4dc", [(m.x + a * 9, m.y + b * 9, m.z) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
    p.back([r, *you, sea], sky=SHEEN(p))
    p.people([r], FREE, come=(.022, -.012, 1.04))
    for f in you[::-1]:
        cut_by(p, [f], [sea], ink.grade, come=(.016, -.008, 1.03))
        q = f.spot("spine_01")
        for k in range(2):
            ripple(p, on, V((q.x, q.y, m.z)), (.34 + .16 * k, .24 + .12 * k), strength=.75 - .3 * k)
    p.glow("e8dcff", (on(.95, -.1, .4), .16, .25), alpha=(.2, .9))
    p.drift("mote", 30, "ffffff", .006, 6, come=(.0, -.05, 1.10))


@scene("Greenwood", "gives", "Pans")
def its_light_runs_out(p, s):
    """Its light runs out under the sea. The point of the crown stays in the sand."""
    m = V((-7.6, -147., .1))
    eye = m + V((.2, 3.3, 1.05))
    p.eye(s, eye, m + V((0, 0, .62)), 50)
    s.without("SP_Far")
    lit(s, "Pans", 62, 34, 1.05)
    on = Set(s, m, eye, m.z)
    sand = [ball(s, on(-.9, -.55, -.10), (1.5, .85, .24), "f2dcc6", rough=.02, seed=2, detail=3), ball(s, on(.35, -.95, -.10), (1.1, .5, .20), "eed3bd", rough=.02, seed=5, detail=3)]
    at = on(-.55, -.62, .36)
    c = shard(s, 3, at, 2.5, 13)
    r = adrift(s, on(1.55, 6.6), .26, on(3.0, 60), low=-.55, droop=-4)
    p.back([c, r, *sand], sky=SHEEN(p))
    p.people([r], lambda q: ink.grade(q, expose=.9, sat=.9, tint="b9b4ff"), alpha=(.62, .15), land=False, come=(.02, .02, .86), outer=.8)
    way = [(q.x, q.y) for q in curve([(x, y, 0) for x, y in ((.60, .86), (.72, .80), (.745, .72), (.655, .645), (.625, .575), (.695, .52), (.715, .475), (.675, .435), (.665, .405), (.690, .378), (.688, .355), (.680, .340))], 12)]
    part = np.linspace(0, len(way) - 1, 6).astype(int)      # thinner and thinner, out to the horizon
    for k, (a, b) in enumerate(zip(part, part[1:])):
        t = .10 + .13 * k
        p.trail(way[a:b + 1], "f4ecff", .0075 * .68 ** k, steps=2, when=(t, t + .13), strength=.95 - .08 * k, comet=False)
        p.trail([(x + .115 * (y - .33), y + .02 * (y - .33)) for x, y in way[a:b + 1]], "b9a4ff", .0038 * .70 ** k, steps=1, when=(t + .05, t + .18), strength=.65, comet=False)
    p.people(sand, lambda q: ink.grade(q, expose=1.06), come=(-.006, 0, 1.03), land=False)
    shine(p, [c], at, .13, .55, come=(-.006, 0, 1.03))
    p.drift("mote", 26, "ffffff", .006, 7, come=(.02, -.04, 1.08))


# the Guard-lord sees who stands before her
def her_staff(crook, foot, tip, bow, size=.84):
    """Her crook (taken from her by her_crook) from one place to another; bow: where its bow goes."""
    z = (V(tip) - V(foot)).normalized()
    x = V(bow) - z * V(bow).dot(z)
    x.normalize()
    y = z.cross(x)
    crook.matrix_world = Matrix.Translation(V(foot)) @ Matrix((x, y, z)).transposed().to_4x4() @ Matrix.Scale(size, 4)
    bpy.context.view_layer.update()
    return crook


@scene("SaltPans", "lowers", "Coast")
def her_staff_goes_down(p, s):
    """She points her staff at you, as the guards did that night. Then she sees the crack in your mask, and it goes down."""
    from scenes import guard
    m = V((-26.6, -427.2, 6.5))
    eye = m + V((.4, -5.4, 1.45))
    p.eye(s, eye, m + V((.10, 0, 1.32)), 57)
    lit(s, "Coast", 56, 36, 1.05)
    on = Set(s, m, eye, m.z)
    a = guard(s).clip("Guard_Idle", share=.2).at(*on(-1.05, -.05)).look(on(1.6, -.9)).nod(-4)
    b = guard(s, True).clip("Guard_Idle", share=.6).at(*on(-1.95, .55)).look(on(1.6, -.5)).nod(-4)
    lady = s.cast("Lady").clip("Guard", share=0.)
    crook = her_crook(s, lady, on(1.9, 0), -on.r)
    lady.at(*on(1.45, .12)).look(on(-3, -.9))
    face = a.spot("Head") + V((0, 0, .10))
    near, far = sorted((1, -1), key=lambda k: -(lady.spot(f"Upper{k}") - m).dot(-on.d))
    tip = face + on.r * .34 - on.d * .05
    foot = on(1.85, .0, 1.12)
    way = (foot - tip).normalized()
    her_staff(crook, tip + way * 1.98, tip, V((0, 0, 1)))
    her_arm(lady, far, tip + way * 1.02, (0, -.2, -1)), her_arm(lady, near, tip + way * 1.55, (0, -.4, -1))
    figs = [a, b, lady, crook]
    p.back(figs, sky=sky(p, "fff0dc", "79a4e6", "ffffff", .8, .62, 6))
    p.people([b], come=(-.014, 0, 1.03))
    p.people([a], come=(-.010, 0, 1.03))
    p.people([lady, crook], HELD, come=(.008, 0, 1.03), alpha=(1, 0), outer=1.2)
    lady.clip("Guard", share=0.).at(*on(1.45, .12)).look(on(-3, -.9))
    her_staff(crook, on(2.15, -.30), on(2.13, -.28, 1), on.r)
    her_arm(lady, near, on(2.15, -.30, 1.12), (0, -.2, -1))
    her_arm(lady, far, lady.spot(f"Upper{far}") + V((0, 0, -.72)) - on.r * .16, (0, -1, 0))
    lady.turn("Head", (1, 0, 0), -16)
    p.people([lady, crook], FREE, come=(.008, 0, 1.03), when=(.40, .72))
    p.glow("fff2d0", (face, .055, .6), when=(.22, .40), alpha=(1, .5))
    p.drift("petal", 20, "f0c8ff", .009, 4, come=(.04, -.04, 1.10))


@scene("SaltPans", "knows", "Coast")
def she_knows_you(p, s):
    """She lays her hand on the mask of one of you."""
    from scenes import guard
    m = V((-26.6, -427.2, 6.5))
    eye = m + V((.3, -3.1, 1.62))
    p.eye(s, eye, m + V((0, 0, 1.50)), 40)
    lit(s, "Coast", 56, 36, 1.05)
    on = Set(s, m, eye, m.z)
    a = guard(s).clip("Guard_Idle", share=.2).at(*on(-.42, -.05)).look(on(1.3, -1.25)).nod(-10)
    b = guard(s, True).clip("Guard_Idle", share=.6).at(*on(-1.15, .75)).look(on(1.5, -.9))
    lady = s.cast("Lady").clip("Guard", share=0.)
    parted(lady, "Hook", keep=False)
    lady.at(*on(.56, .24)).look(on(-1.6, -.95))
    near, far = sorted((1, -1), key=lambda k: -(lady.spot(f"Upper{k}") - m).dot(-on.d))
    her_bow(lady, 8)
    face = a.spot("Head") + a._axes() @ V((.10, .10, .05))
    way = (face - lady.spot(f"Upper{near}")).normalized()
    her_arm(lady, near, face - way * .16 - on.d * .07, (0, -.2, -1), flat=True)
    her_arm(lady, far, lady.spot(f"Upper{far}") + V((0, 0, -.72)), (0, -1, 0))
    lady.turn("Head", (1, 0, 0), -12)
    figs = [a, b, lady]
    p.back(figs, sky=sky(p, "fff0dc", "79a4e6", "ffffff", .8, .62, 6), far=5)
    p.people([b], come=(-.012, 0, 1.03))
    p.people([a], come=(0, 0, 1.03))
    p.people([lady], FREE, come=(.006, 0, 1.03))
    p.glow("fff0cc", (face, .12, .4), alpha=(.1, 1))
    p.drift("petal", 14, "f0c8ff", .012, 6, come=(.04, -.04, 1.10))


@scene("SaltPans", "gives", "Coast")
def her_point(p, s):
    """The point of the crown lies in her open hand, for the two of you."""
    from scenes import guard, slung
    m = V((-26.6, -427.2, 6.5))
    eye = m + V((.3, -4.3, 1.50))
    p.eye(s, eye, m + V((0, 0, 1.30)), 44)
    lit(s, "Coast", 56, 36, 1.05)
    on = Set(s, m, eye, m.z)
    at = on(.06, -.18, 1.20)
    lady = s.cast("Lady").clip("Guard", share=0.)
    crook = her_crook(s, lady, on(1.45, -.12), on.r)
    lady.at(*on(.84, .22)).look(on(-1.6, -.75))
    near, far = sorted((1, -1), key=lambda k: -(lady.spot(f"Upper{k}") - m).dot(-on.d))
    her_bow(lady, 10)
    her_arm(lady, near, on(1.45, -.12, 1.14), (0, -.2, -1)), her_arm(lady, far, at + on.r * .20 - V((0, 0, .04)), (0, -.3, -1), flat=True)
    lady.turn("Head", (1, 0, 0), -14)
    a = slung(s, guard(s, sword=False).clip("Guard_Idle", share=.2).at(*on(-.72, .02)).look(on(1.3, -.75)).bow(8).nod(10))
    b = slung(s, guard(s, True, sword=False).clip("Guard_Idle", share=.6).at(*on(-1.42, .62)).look(on(1.5, -.7)).nod(6))
    a.reach("_l", at - on.r * .24 - V((0, 0, .08)), (-.4, 0, -1)).palm("_l", (1, 0, .2), (0, .2, 1)).fingers("_l", .15)
    at = lady.spot(f"Fingers{far}") - on.r * .03 + V((0, 0, .04))
    c = shard(s, 2, at + V((0, 0, .16)), 1.9)
    figs = [a, b, lady, crook]
    p.back(figs, sky=sky(p, "fff0dc", "79a4e6", "ffffff", .8, .62, 6))
    p.people([b], come=(-.014, 0, 1.03))
    p.people([lady, crook], FREE, come=(.008, 0, 1.03))
    p.people([a], come=(-.008, 0, 1.03))
    shine(p, [c], at + V((0, 0, .16)), .10, .6)
    p.drift("petal", 18, "f0c8ff", .010, 8, come=(.04, -.04, 1.10))


# ---- and you two go on ------------------------------------------------------------------------------------------------------
@scene("WarFront", "found", "MillDay")
def the_strip_is_found(p, s):
    """On the mill's fence hangs a torn strip of the kite's tail. One of you ties it round the grip of the sword, and there it stays."""
    from scenes import guard, slung, wield
    m = V((-.6, .2, 0))
    m.z = s.ground(m.x, m.y)
    eye = m + V((1.5, 4.5, 1.30))
    p.eye(s, eye, m + V((0, 0, 1.10)), 46)
    lit(s, "MillDay", 40, 40, 1.05)
    s.without("MC_LowWall")
    on = Set(s, m, eye, m.z)
    wood = []
    for u, v in ((-2.9, .75), (-1.28, .55), (.30, .95), (1.95, 1.30)):                 # the fence
        wood.append(stick(s, [on(u, v, -.1), on(u + .02, v, 1.02)], .062, "8a5f45", r1=.055))
    for (a, b), (c, d), h in (((-3.3, .75), (-1.2, .50), .86), ((-3.3, .72), (-1.2, .50), .46), ((-1.36, .50), (.42, .92), .82), ((-1.36, .50), (.42, .92), .44), ((.22, .90), (2.6, 1.34), .86), ((.22, .90), (2.6, 1.34), .46)):
        wood.append(stick(s, [on(a, b, h + .03), on((a + c) / 2, (b + d) / 2, h), on(c, d, h + .02)], .045, "9c6f50", r1=.042))
    nail = on(-1.30, .46, .93)                              # a last scrap of it is still caught on the post
    scrap = [ribbon(s, [nail + on.r * (-.30 * t) + V((0, 0, .05 * np.sin(6 * t) - .10 * t)) - on.d * .03 for t in np.linspace(0, 1, 9)], [.05 * (1 - .5 * t) for t in np.linspace(0, 1, 9)], V((0, 0, 1)))]
    a = guard(s, sword=False).clip("Guard_Idle", share=.2).at(*on(-.12, .0)).look(on(.45, -3)).bow(6)
    sword = s.cast("Sword")
    grip = on(.06, -.36, 1.06)
    wield(a, sword, grip, -on.r * .46 - on.d * .10 - V((0, 0, .9)), flat=-on.d, hands="r")
    grip_strip(s, sword, wind=(.75, .55), long=.46)
    fall = (on.r * .75 + V((0, 0, .55 - 1))).normalized()
    end = sword.objects[-2]
    way = [end.matrix_world @ v.co for v in end.data.vertices]
    hold = way[-4].lerp(way[-3], .5)
    a.reach("_l", hold + on.r * .02 + V((0, 0, .01)), (-.5, -.3, -1)).palm("_l", tuple(-on.r), tuple(V((0, 0, 1)) - on.r * .3), own=False).fingers("_l", .75)
    a.nod(20, -6)
    b = slung(s, guard(s, True, sword=False).clip("Guard_Idle", share=.6).at(*on(1.02, .22)).look(on(-.1, -1.1)).bow(10).nod(14))
    figs = [a, b, *wood, *scrap, sword]
    p.back(figs, sky=by_day(p))
    p.people(wood, come=(0, 0, 1.02))
    p.people(scrap, KITE, come=(0, 0, 1.02), outer=1.2)
    p.people([b], come=(.010, 0, 1.03))
    p.people([a, sword], come=(-.006, 0, 1.03))
    p.glow("ffd0da", (hold, .10, .30), alpha=(.1, 1), come=(-.006, 0, 1.03))
    p.drift("petal", 24, "f6c4dc", .011, 5, come=(.05, -.05, 1.12))


@scene("SaltPans", "sees", "Coast")
def she_sees_you_off(p, s):
    """She stays behind by the sea. Her arm points the way this time; one of you would rather stay, and the other takes him by the hand."""
    from scenes import guard, slung
    m = V((-27.4, -426.6, 6.5))
    eye = m + V((.4, -5.2, 1.28))
    p.eye(s, eye, m + V((.02, 0, 1.36)), 45)
    lit(s, "Coast", 58, 34, 1.05)
    on = Set(s, m, eye, m.z)
    lady = s.cast("Lady").clip("Guard", share=0.)
    crook = her_crook(s, lady, on(-1.28, -.62), -on.r)
    lady.at(*on(-.74, -.58)).look(on(1.1, -2.8))
    near, far = sorted((1, -1), key=lambda k: -(lady.spot(f"Upper{k}") - m).dot(-on.r))
    at = lady.spot(f"Upper{far}")
    her_arm(lady, near, on(-1.28, -.62, 1.10), (0, -.2, -1)), her_arm(lady, far, at + (on.r + on.d * .10 + V((0, 0, .20))) * 2, (0, 0, -1), flat=True)
    a = slung(s, guard(s, sword=False).clip("Walk_Loop", share=.25).at(*on(1.46, 1.10)).look(on(4, -.6)))
    b = slung(s, guard(s, True, sword=False).clip("Guard_Idle", share=.6).at(*on(.80, 1.02)).look(on(-1.0, -2.0)))
    hand = (a.spot("spine_02") + b.spot("spine_02")) / 2 - V((0, 0, .10)) - on.d * .16
    back = max(("_l", "_r"), key=lambda q: (b.spot("upperarm" + q) - on.m).dot(on.r))
    b.reach(back, hand - on.r * .03, (.5 if back == "_r" else -.5, -.2, -1)).fingers(back, .7)
    near_, far_ = sorted(("_l", "_r"), key=lambda q: (a.spot("upperarm" + q) - on.m).dot(on.d))
    a.reach(near_, hand + on.r * .03, (.5 if near_ == "_r" else -.5, -.6, -.6)).fingers(near_, .7)
    grip_strip(s, a, wind=(-.8, .3))
    figs = [lady, crook, a, b]
    p.back(figs, sky=sky(p, "fff0dc", "79a4e6", "ffffff", .8, .62, 6))
    p.people([b], come=(.016, 0, 1.03))
    p.people([a], come=(.020, 0, 1.03))
    p.people([lady, crook], FREE, come=(-.008, 0, 1.03))
    p.drift("petal", 20, "f0c8ff", .009, 4, come=(.06, -.03, 1.10))


@scene("Highmarch", "listen", "Valley")
def they_hear_it_once_more(p, s):
    """The wind brings the bell once more. You two look the same way: over the hills, to where it is violet."""
    from scenes import guard, slung
    m = V((-10.6, -33.4, 12.0))
    eye = m + V((1.2, 4.6, 1.55))
    p.eye(s, eye, m + V((.05, 0, 1.36)), 52)
    lit(s, "Valley", 40, 34, 1.05)
    s.without("LV_Kite")
    on = Set(s, m, eye, m.z)
    a = slung(s, guard(s, sword=False).clip("Guard_Idle", share=.2).at(*on(-.62, .06)).look(on(3.2, -1.5)).nod(-6))
    b = slung(s, guard(s, True, sword=False).clip("Guard_Idle", share=.6).at(*on(-.04, -.10)).look(on(3.4, -1.7)).nod(-6))
    near = min(("upperarm_r", "upperarm_l"), key=lambda q: (b.spot(q) - on.m).dot(on.r))
    a.reach("_l", b.spot(near) + V((0, 0, .08)) + on.d * .03, (-.5, -.6, -1)).palm("_l", (0, 0, -1), (0, 1, 0)).fingers("_l", .25)
    grip_strip(s, a, wind=(.9, .5))
    p.back([a, b], sky=sky(p, "ffe6cc", "8fb6e8", "fff6ee", .6, .6, 7))
    p.glow("8a3cff", ((1.0, .50), .24, .85), ((.93, .46), .13, .6), alpha=(.25, 1))
    p.glow("c48cff", ((1.0, .47), .10, .8), alpha=(.1, 1))
    here = (-.10, .36)                                      # the bell is behind them, out of the picture
    rings_of(p, here, count=4, first=.18, step=.12, strength=.42, colour="ffe7a8", when=(.02, .75))
    p.people([b], come=(-.006, 0, 1.03))
    p.people([a], come=(-.006, 0, 1.03))
    p.trail([on(-3.5 + 7.5 * t, .9, 1.75 + .12 * np.sin(7 * t)) for t in np.linspace(0, 1, 40)], "ffffff", .0016, steps=3, when=(.10, .6), strength=.45)
    p.drift("petal", 22, "ffe2ee", .008, 6, come=(.14, -.02, 1.06))
