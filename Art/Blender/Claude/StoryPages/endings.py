"""
The pages of the end (endboards.py): what the crown can be, and what comes of it. They live on being remembered: the king's frame (reign), the
village's (years), the young tree, the crown bursting (opening) and the stone in which one wakes are drawn from the same places as before.
"""
import numpy as np

import inkkit as ink
from drawing import finish
from folk import aged, face_of, staff
from inkkit import F
from journey import from_behind, middle
from last import hare, keel, TREE
from opening import ablaze, cracked, curtain, kite_in, over_town
from plants import ball, flowers, tree
from reign import BLOOMS, frame, LOST, on_land, picture, ring, tide_of, TIMES, WIDE, crown_light, land_of, within, behind_him
from scenes import absent, AMBER, CLOAKS, crown, flatly, GOLD, golden, guard, king, lit, look, lost, put_on, scene, sheet, sky, slung, stick, thorns, turned, V, VIOLET, wield
from stagekit import bpy, CLAUDE, lin, Matrix, toon

DEEP, LILAC = "8f45ff", "c9a4ff"


# ---- things that several of these pages need ----------------------------------------------------------------------------
def kite(s, at, size, tail=6):
    """The pear kite of the lost one, wherever one is (opening.kite_in can only take it from the valley's own land)."""
    known = bpy.data.objects.get("LV_Kite")
    if known is None:
        with bpy.data.libraries.load(str(CLAUDE / "LostValleyLand/LostValleyLand.blend")) as (_, here):
            here.objects = ["LV_Kite"]
        known = here.objects[0]
        from stagekit import land_paint
        for m in known.data.materials:
            land_paint(m)
    known.use_fake_user = True
    o = s.link(known.copy())
    o.hide_render = False
    c = sum((V(q) for q in o.bound_box), V()) / 8
    o.matrix_world = Matrix.Translation(V(at)) @ Matrix.Rotation(np.radians(-24), 4, "Y") @ Matrix.Scale(size, 4) @ Matrix.Translation(-c)
    a = V(at) - V((.42 * size, 0, .9 * size))
    bpy.context.view_layer.update()
    return [o, stick(s, [a + V((-.35 * k + .25 * np.sin(k * 1.4), 0, -.42 * k)) * size * .5 for k in range(tail)], .05 * size * .5, "f0667c", r1=.02 * size)] if tail else [o]


def crowned(f, c, size=1.24, up=1.655):
    """On the hood of one of you: it goes round it, as on a head."""
    return f.carry(c, "Head", (0, -.012, up), (7, 0, 0), size)


def only_arm(g, side="_r"):
    """Nothing of him but one arm: nobody can say whose hand it is."""
    import bmesh
    for o in g.meshes:
        if o.hide_render:
            continue
        names = {v.index: v.name for v in o.vertex_groups}
        o.data, b = o.data.copy(), bmesh.new()
        b.from_mesh(o.data)
        deform = b.verts.layers.deform.active
        arm = lambda v: bool(v[deform]) and names[max(v[deform].items(), key=lambda q: q[1])[0]].endswith(side) and not names[max(v[deform].items(), key=lambda q: q[1])[0]].startswith(("clavicle", "thigh", "calf", "foot", "ball"))
        bmesh.ops.delete(b, geom=[v for v in b.verts if not arm(v)], context="VERTS")
        b.to_mesh(o.data)
        b.free()
    return g


def sits(f, x, y, z, size=1., yaw=180):
    """On a seat whose front edge is at y (he looks along +y at yaw 0): the thighs lie on it, the shins hang down. z: the seat's height."""
    f.at(x, y, z - .93 * size, size=size, yaw=yaw)
    for q, side in ((1, "_r"), (-1, "_l")):
        f.aim("thigh" + side, "calf" + side, (.18 * q, 1, .02)).aim("calf" + side, "foot" + side, (.02 * q, .10, -1)).aim("foot" + side, "ball" + side, (.12 * q, 1, -.45))
    return f


def cut(p, figs, walls=(), after=None, come=(0, 0, 1.), when=None, alpha=(1, 1), end=(0, 0, 1.), dye=True, **how):
    """Board.people, but what stands before them is said, not taken from the land: for pictures that have none."""
    from scenes import white
    s = p.s
    how = p.finely({"outer": 1.7, "inner": .85, **how})
    a = finish(s.shoot(p.w, p.h, only=figs, holdout=walls), **how)
    p.put(np.dstack([after(a[..., :3]) if after else a[..., :3], a[..., 3]]), come, when=when, alpha=alpha, end=end)
    for f in [f for f in figs if dye and getattr(f, "dye", 0)]:
        back = white(f)
        shot = s.shoot(p.w, p.h, only=[f], holdout=[*walls, *(g for g in figs if g is not f)])
        back()
        b, cloth = finish(shot, **how), ink.resize(np.ascontiguousarray(shot.rgba[..., 3]), p.w, p.h, "triangle")
        if cloth.max() > .02:
            p.put(np.dstack([after(b[..., :3]) if after else b[..., :3], np.clip(cloth, 0, 1)]), come, when=when, alpha=alpha, dye=f.dye, end=end)
    return p


def runs(f, long=1.):
    """In full run, one leg ahead (for figures with the Keeper's bones or the guard's)."""
    f.bow(14)
    f.aim("thigh_r", "calf_r", (.05, .85 * long, -.62)).aim("calf_r", "foot_r", (.0, .10, -1))
    f.aim("thigh_l", "calf_l", (-.05, -.45 * long, -1)).aim("calf_l", "foot_l", (.0, -1, -.25))
    return f


# ---- the king's frame, with whoever or whatever is in it --------------------------------------------------------------------
def masked_king(s, hands=(.80, .22, 1.56), bow=-4, nod=-2):
    """Where the young king stood (reign.stands), one of you: the same arms round the same land."""
    k = guard(s, sword=False).clip("Guard_Idle", share=.3)
    k.at(0, 15.2, -11.9, yaw=180, size=9.2).bow(bow).nod(nod)
    x, y, z = hands
    for side, q in (("_r", 1), ("_l", -1)):
        k.reach(side, V((x * q, y, z)), (.6 * q, -.5, -.8), own=True).palm(side, (.75 * q, .55, .05), (0, .25, -1)).fingers(side, .08)
    c = crown(s)
    crowned(k, c)
    return [k, c]


def realm(p, s, tide, who=None, time=1, light=None, valley=BLOOMS, wild=None, roots=0., plain=None, seen=None, how=None, more=(), map_=None, heaven=None):
    """
    A moment of the frame `young` on the first page of all (reign.picture), without him or with somebody else in his place.
    light: how strong the ring is, None for no ring. seen: the camera, if it is not that of the first page. more: what else stands on the land. -> picture, who, everything else
    """
    t = {**TIMES[time], **(how or {})}
    s.clear()
    (seen or frame)(p, s)
    s.look = look(edge=.7, rim="ffe2a0" if time < 4 else "c9a4ff")
    s.sun(t["sun"][0], t["sun"][1], -38, 40)
    s.air(*t["air"])
    him = who(s) if who else []
    ground = sheet(s, "Plain", plain or t["plain"], [(-90, -40, -.12), (90, -40, -.12), (90, 13, -.12), (-90, 13, -.12)])
    rest = [map_(s) if map_ else land_of(s, 0, False), ground, *(tide_of(s, tide, wild if wild else .8 + .25 * min(tide, 2), valley=valley) if tide is not None else ()), *behind_him(s, roots), *(more(s) if more else ())]
    a = finish(s.shoot(p.w, p.h, only=[*rest, *him]), outer=1.7 * p.fine, inner=.8 * p.fine)
    a = ink.over(heaven(p) if heaven else sky(p, *t["sky"], .75, .46, 11), a)
    a = ink.grade(a, expose=t["expose"], tint=t["tint"], contrast=1.05, sat=1.08)
    if light:
        line = ring(0.)
        a = ink.over(a, curtain(p, [on_land(q) for q in np.vstack([line, line[:1]])], .55 + .75 * light, min(1., .25 + .8 * light), colour=t["light"], thick=.0018 + .0020 * light))
    return a, him, rest


GRADED = lambda t: lambda a: ink.grade(a, expose=TIMES[t]["expose"], tint=TIMES[t]["tint"], contrast=1.05, sat=1.08)


# ---- LastChoice: two halves of one page, the same picture twice ---------------------------------------------------------------
def tall_frame(p, s):
    """The king's frame in half a page: the ring as wide, more sky over it and more ground before it."""
    p.eye(s, (0, -28.0, 16.0), (0, 2.6, 1.1), 47)


@scene("LastChoice", "keep")
def keep(p, s):
    """All there is, and the gold round it, and the crown where the young king's head was. And he waves."""
    a, _, rest = realm(p, s, .12, light=1.1, seen=tall_frame)
    p.painting(a, come=(0, 0, 1.04))
    c = crown(s).at(0, 15.2, 4.9, tip=8, size=14.)
    top = V((0, 15.2, 7.0))
    p.painting(ink.rays(p.w, p.h, "ffd15a", p.on(top), range(0, 360, 15), .034, .95, .50, 5), add=True, come=(0, 0, 1.), alpha=(.4, .85))
    p.glow("ffc64a", (top, .30, .55), alpha=(.4, .9))
    cut(p, [c], after=ablaze, come=(0, 0, 1.02), outer=2.2)
    # He, close, as he stood in the valley: this is what it would be for.
    f = aged(s, "boy", 1.12, -20.4, 6.30, size=3.65)
    f.look((0, -28, 0), 6).nod(-2, 6, 6)
    m = f.root.matrix_world.copy()
    f.reach("_r", m @ V((.60, .10, 2.02)), (.8, -.2, -1)).palm("_r", (.15, .1, 1), (.1, 1, 0)).fingers("_r", .05)
    f.reach("_l", m @ V((-.40, .22, 1.16)), (-.8, -.2, -.5)).fingers("_l", .8)
    face_of(s, f)
    k = kite(s, m @ V((-.98, -.25, 1.66)), 1.0, 5)
    line = stick(s, [f.spot("hand_l"), m @ V((-.75, -.1, 1.28)), m @ V((-.92, -.2, 1.48))], .015, "f4ecd8")
    cut(p, [*k, line, f], after=lambda a: ink.grade(a, sat=1.12, expose=1.04, tint="fff2dc"), come=(0, -.02, 1.03), outer=2.4)
    p.drift("petal", 30, "ffe2ec", .010, 4)


@scene("LastChoice", "give")
def give(p, s):
    """The same crown in the same place, and under it a hole as round as the ring. What is in it can't be seen."""
    tall_frame(p, s)
    s.look = look(edge=.9, rim="8f9cff")
    s.air("4a4a86", .50)
    s.sun(1.0, "a9b4ff", -46, 34)
    n, q = 72, np.random.default_rng(7)
    turn = np.linspace(0, 2 * np.pi, n, endpoint=False)
    rough = 1 + .035 * np.sin(turn * 5 + 1) + .03 * np.sin(turn * 9) + q.uniform(-.018, .018, n)
    line = lambda k, z, wob=1.: [(np.cos(w) * 11.2 * (1 + (r - 1) * wob) * k, .24 + np.sin(w) * 8.3 * (1 + (r - 1) * wob) * k, z) for w, r in zip(turn, rough)]
    from reign import band  # noqa: F401
    data = bpy.data.meshes.new("Earth")
    rings = [line(1., 0.), line(1.05, .42), line(1.16, .60), line(1.34, .25), line(1.8, .0), line(8., -.1)]
    data.from_pydata([v for r in rings for v in r], [], [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(len(rings) - 1) for i in range(n)])
    m = bpy.data.materials.new("Earth")
    data.materials.append(toon(m, s.look, lin("5a4148")))
    earth = s.link(bpy.data.objects.new("Earth", data))
    wall = bpy.data.meshes.new("Wall")
    deep = [line(1., 0.), line(.985, -1.2), line(.96, -3.2)]
    wall.from_pydata([v for r in deep for v in r], [], [(j * n + i, (j + 1) * n + i, (j + 1) * n + (i + 1) % n, j * n + (i + 1) % n) for j in range(2) for i in range(n)])
    m = bpy.data.materials.new("Wall")
    wall.materials.append(toon(m, s.look, lin("33242f")))
    wall = s.link(bpy.data.objects.new("Wall", wall))
    clods = [ball(s, (np.cos(w) * 11.2 * k, .24 + np.sin(w) * 8.3 * k, .45), (r, r * .9, r * .6), ("5a4148", "6a4d50", "4a353e")[i % 3], 40 * i, 2, .16, i) for i, (w, k, r) in enumerate(zip(q.uniform(0, 6.28, 58), q.uniform(1.03, 1.5, 58), q.uniform(.14, .55, 58)))]
    hole = sheet(s, "Hole", "050308", line(.99, -1.6))
    a = finish(s.shoot(p.w, p.h, only=[earth, wall, hole, *clods]), outer=1.7 * p.fine, inner=.8 * p.fine)
    a = ink.over(sky(p, "2c2748", "0c0a18", "3a3260", .30, .46, 21), a)
    yy, xx = np.mgrid[0:p.h, 0:p.w].astype(F)                # nothing round it can be made out
    cx, cy = p.on((0, .24, 0))
    far = np.hypot((xx / p.w - cx) / .60, (yy / p.h - cy) / .235)
    a = ink.grade(a, contrast=1.10, expose=1.05) * (1 - .97 * ink.smooth(far, .80, 1.45))[..., None]
    p.painting(a, come=(0, 0, 1.04))
    c = crown(s).at(0, 15.2, 4.9, tip=8, lean=-9, size=14.)
    top = V((0, 15.2, 7.0))
    p.glow("ffc64a", (top, .30, .42), alpha=(1, .8))
    # One hand, from above, and nobody can say whose: it holds the crown by its rim.
    grip, big = V((1.55, 16.4, 8.6)), 18.
    g = guard(s, sword=False).at(0, 0, 0, yaw=60, size=big)
    g.at(*(grip + V((4.4, .2, 8.0)) - g.spot("upperarm_r")), yaw=60, size=big)
    g.reach("_r", grip + V((.3, .1, 1.1)), (1, .2, 0)).palm("_r", (-.45, -.1, -.9), (-1, .1, .35), own=False).fingers("_r", .55)
    only_arm(g)
    s.lamp(top + V((0, -5, -1)), "ffc860", 2600, .8)
    cut(p, [c, g], after=lambda a: ink.grade(a, contrast=1.12, expose=.94, tint="fff0dc"), come=(0, 0, 1.02), outer=2.2, dye=False)
    p.glow("ffd873", (top, .10, .35))


# ---- the throne: one frame for a whole life, and for all the lives after it ------------------------------------------------
TX, TY, SEAT = 12.5, -231.95, 4.16


def at_throne(p, s):
    p.eye(s, (TX - .66, TY + 8.0, 4.56), (TX - .56, TY, 4.16), 28)
    s.without("OC_Crown")


def seated(s, lean=0.):
    """The one king: the mask, the crown, always the same."""
    k = guard(s, sword=False).clip("Guard_Idle", share=.3)
    sits(k, TX + .30, TY + .55, SEAT + .10, 1.22, yaw=0)
    k.bow(4, lean).nod(6, 14)
    for q, side in ((1, "_r"), (-1, "_l")):
        k.reach(side, V((TX + .30 + .56 * q, TY + 1.10, SEAT + .20)), (.9 * q, -.5, -.2)).palm(side, (.1 * q, .8, -.5), (0, -.3, -1)).fingers(side, .15)
    c = crown(s)
    crowned(k, c)
    return k, c


def split(c, much, seed=5):
    """The crown's nine pieces move apart on his head. much: 0 whole, 1 hardly held together."""
    q = np.random.default_rng(seed)
    for o in c.meshes:
        if o.hide_render:
            continue
        m = sum((V(v) for v in o.bound_box), V()) / 8
        out = V((m.x, m.y, 0)).normalized()
        o.matrix_basis = Matrix.Translation(out * .035 * much + V((0, 0, q.uniform(-.012, .035) * much))) @ o.matrix_basis @ Matrix.Rotation(q.uniform(-.22, .22) * much, 4, "Y")
    bpy.context.view_layer.update()
    return c


BESIDE = TX - 1.42, TY + 2.10


def beside_him(s, age, ghost=None, mood="glad"):
    """The friend at that age beside the throne, or, without an age, what he leaves there. -> everything of him, and he"""
    x, y = BESIDE
    z = s.ground(x, y)
    if age is None:
        return kite(s, (x + .14, y - .25, z + .50), .52, 4), None
    f = aged(s, age, x, y, z, **({"ghost": ghost} if ghost else {}))
    f.look((TX - .5, TY + 8.6, 0), dict(boy=-22, man=-14, old=-18)[age])
    m = f.root.matrix_world.copy()
    if age == "boy":
        f.nod(-10, -20, 6)
        f.reach("_l", m @ V((-.50, .10, 1.72)), (-.7, -.2, -1)).fingers("_l", .8)
        things = kite(s, f.spot("hand_l") + V((-.02, -.12, .36)), .38, 6)
    elif age == "man":
        f.nod(0, -16)
        f.reach("_r", V((TX - .62, TY + 1.25, SEAT + .16)), (.7, -.5, -.6)).fingers("_r", .1)
        things = []
    else:
        f.bow(24).nod(-6, -18)
        staff(s, f)
        things = []
    face_of(s, f, mood)
    return [f, *things], f


# The day goes over the throne as over a sundial: where the sun stands, how strong, its colour, the air, and the tint over it all.
DAY = dict(boy=(58, 24, 1.05, "ffdf9c", "c8c0f0", .85, "fff0cf", 1.10), man=(20, 52, 1.12, "fff4e0", "c4ccf4", .85, "ffffff", 1.06),
           old=(-58, 18, .95, "ffa862", "b8a0dc", .75, "ffdcc0", .98), empty=(-70, 30, .30, "9aa6ff", "6f74c4", .62, "bfc2ff", .74))


def by_day(s, age):
    side, high, strong, sun, air, much, tint, expose = DAY[age or "empty"]
    s.sun(3. * strong, sun, side, high)
    s.air(air, much)
    return lambda a: ink.grade(a, expose=expose, tint=tint, contrast=1.06, sat=1.06)


def life(p, s, age, cracks=0.):
    """One picture of the frame at the throne."""
    s.clear()
    at_throne(p, s)
    tone = by_day(s, age)
    k, c = seated(s)
    split(c, cracks)
    his, _ = beside_him(s, age)
    p.back([k, c, *his], tone, come=(0, 0, 1.02))
    p.people(his, tone, come=(0, 0, 1.01))
    p.people([k, c], tone, come=(0, 0, 1.01))
    p.people([c], lambda a: ablaze(a) if age else ink.grade(a, expose=.9), come=(0, 0, 1.01))
    head = c.root.matrix_world.translation
    p.glow(GOLD, (head, .16, .40 if age else .25))
    if age is None:
        p.glow("9ab0ff", ((.76, .76), .26, .42), alpha=(.4, 1))


for age_ in ("boy", "man", "old", "empty"):
    scene("EndHoldOn", age_, "Capital")(lambda p, s, a=age_: life(p, s, None if a == "empty" else a, cracks=dict(boy=.10, man=.12, old=.16, empty=.2)[a]))


@scene("EndHoldOn", "king")
def one_king(p, s):
    """The first picture of all once more. In his place one of you, with the mask; the ring closes, the violet goes, and the city is safe."""
    a, *_ = realm(p, s, .80, masked_king)
    p.painting(a, come=(0, 0, 1.03))
    line = [on_land(q, .15) for q in np.vstack([WIDE[len(WIDE) // 2:], WIDE[:len(WIDE) // 2]])]
    p.trail(line[::4], "ffcf5a", .0040, steps=6, when=(.10, .36), comet=False)
    a, him, rest = realm(p, s, .12, masked_king, light=1.15)
    p.painting(a, come=(0, 0, 1.03), when=(.34, .52))
    k, c = him
    head = c.root.matrix_world.translation + V((0, 0, .5))
    p.painting(ink.rays(p.w, p.h, "ffd15a", p.on(head), range(0, 360, 15), .030, .80, .60, 5), add=True, come=(0, 0, 1.), alpha=(.25, .8))
    p.painting(ink.light(p.w // 2, p.h // 2, "ffc64a", [(*p.on(head), .20 / p.rest, .60)]), add=True, come=(0, 0, 1.), alpha=(.25, .8))
    cut(p, him, rest, GRADED(1), come=(0, 0, 1.03))
    p.glow("ffd873", (head + V((0, 0, .3)), .055, .50), alpha=(.25, .8))
    p.glow("fff0b0", *((on_land(q, .3), .035, .50) for q in WIDE[::47]), when=(.36, .52), alpha=(1, .15))
    p.drift("petal", 26, "fff0d8", .006, 4)


FLOOR = TX - 2.6, TY + 5.4                                  # before the throne, where they meet


@scene("EndHoldOn", "returns", "Capital")
def returns(p, s):
    """He has come down from the throne and kneels; and out of the gold his friend runs to him, small, with the kite."""
    x, y = FLOOR
    z = s.ground(x, y)
    p.eye(s, (x - .15, y + 6.0, z + 1.25), (x - .15, y, z + .92), 50)
    s.without("OC_Crown")
    s.look = look(edge=.8, rim="ffe2a0")
    lit(s, "Capital", -64, 26, 1.05)
    k = keel(guard(s, sword=False), x + 1.55, y, z).look((x - 3, y + 1.0, 0))
    k.bow(-6).nod(-10, -12)
    m = k.root.matrix_world.copy()
    for side, q in (("_r", 1), ("_l", -1)):
        k.reach(side, m @ V((.70 * q, .52, .98 + .10 * (q < 0))), (.6 * q, -.4, -1)).palm(side, (.65 * q, 1, .15), (-.8 * q, .5, .4)).fingers(side, .08)
    c = crown(s)
    crowned(k, c)
    f = aged(s, "boy", x - .52, y + .06, z + .06)
    f.look((x + 3, y + 1.0, 0))
    runs(f).nod(-14, 0)
    m = f.root.matrix_world.copy()
    f.reach("_r", m @ V((.42, .62, 1.30)), (.6, -.3, -1)).fingers("_r", .1)
    f.reach("_l", m @ V((-.45, -.45, 1.50)), (-.6, -.3, -1)).fingers("_l", .8)
    face_of(s, f, "laugh")
    kites = kite(s, (x - 1.95, y - .3, z + 1.42), .50)
    line = stick(s, [f.spot("hand_l"), V((x - 1.25, y - .1, z + 1.10)), V((x - 1.80, y - .3, z + 1.24))], .008, "f4ecd8")
    his = [f, *kites, line]
    warm = lambda a: ink.grade(a, expose=1.02, tint="ffe9b8", sat=1.10, contrast=1.04)
    p.back([k, c, *his], warm, come=(.01, 0, 1.05))
    p.painting(ink.rays(p.w, p.h, "ffd15a", p.on((x - 2.1, y - .4, z + 1.0)), range(0, 360, 13), .035, .9, .45, 5), add=True, come=(0, 0, 1.))
    p.glow("ffc64a", ((x - 2.1, y - .4, z + 1.0), .34, .75), ((x - .5, y, z + .8), .13, .30))
    p.people(his, lambda a: ink.grade(a, sat=1.15, expose=1.08, tint="fff2d8"), come=(-.06, 0, 1.03))
    p.people([k, c], lambda a: ink.grade(a, sat=1.05, expose=1.02, tint="fff0d4"), come=(.01, 0, 1.03))
    p.people([c], ablaze, come=(.01, 0, 1.03))
    p.glow(GOLD, (c.root.matrix_world.translation, .06, .45))
    p.drift("splinter", 46, "ffe2a0", .012, 5, come=(-.10, 0, 1.08))


def close_crown(p, s, cracks, tone="gold", sky_=("ffe6b0", "e8b466", "fff4d8")):
    """The frame of `cracks` (opening): the crown close, on the mask. cracks: how many of the opening's lines are in it."""
    p.eye(s, (.30, -2.75, 1.76), (.01, 0, 1.63), 26)
    s.look = look(edge=1., rim="ffe2a0" if tone == "gold" else "c9a4ff")
    s.air("d8c8f0" if tone == "gold" else "7f6cc8", .8)
    s.sun(2.4, "ffe8c0", 50, 38)
    k = guard(s, sword=False).clip("Guard_Idle", share=.3).at(0, 0, 0, yaw=172).nod(-2)
    c = crown(s)
    crowned(k, c)
    top = c.root.matrix_world.translation + V((0, 0, .10))
    s.lamp(top + V((0, -.55, .15)), "ffc860", 7, .05)
    p.painting(sky(p, *sky_, .5, .8, 9), come=(0, 0, 1.05))
    p.painting(ink.rays(p.w, p.h, "ffe08a", p.on(top), range(0, 360, 18), .05, .8, .35, 4), add=True, come=(0, 0, 1.))
    cut(p, [k, c], come=(0, 0, 1.05), outer=2.)
    cut(p, [c], after=ablaze, come=(0, 0, 1.05), outer=2.4, dye=False)
    m = c.root.matrix_world
    front = min(np.linspace(0, 2 * np.pi, 72), key=lambda a: (m @ V((np.sin(a) * .13, np.cos(a) * .13, 0)) - s.cam.matrix_world.translation).length)

    def crack(a, low, high, lean, seed):
        r = np.random.default_rng(seed)
        h = low + (high - low) * np.r_[0, np.sort(r.uniform(.1, .9, 5)), 1]
        b = a + lean * np.linspace(0, 1, 7) + np.r_[0, r.uniform(.02, .055, 5) * r.choice((-1, 1), 5), 0]
        return [p.on(m @ V((np.sin(front + i) * .143, np.cos(front + i) * .143, e))) for i, e in zip(b, h)]
    if cracks == 1:
        cracked(p, [crack(-.12, -.030, .115, .16, 1)], .0050, (.42, .50), (0, 0, 1.05))
        p.glow("e0b8ff", (V(m @ V((np.sin(front - .06) * .143, np.cos(front - .06) * .143, .04))), .10, .5), when=(.42, .50), alpha=(1, .35))
    return k, c, top


@scene("EndHoldOn", "chip")
def chip(p, s):
    """Close, as on the roof long ago: one small crack."""
    close_crown(p, s, 1)


@scene("EndHoldOn", "asks", "Capital")
def asks(p, s):
    """Dark. His hand, full of the crown's light, over the place where nobody is; the kite lies there. It is asked of whoever sits here."""
    x, y = BESIDE
    x, y = x - .10, y + .9
    z = s.ground(x, y)
    p.eye(s, (x + .30, y + 4.1, z + 1.22), (x + .30, y, z + .92), 46)
    s.without("OC_Crown")
    s.look = look(edge=1., rim="ffcf70")
    s.air("4a4c98", .50)
    s.sun(.7, "8f9cff", -70, 34)
    k = keel(guard(s, sword=False), x + .98, y - .10, z).look((x - 1.2, y + .55, 0))
    k.bow(10).nod(6, -14)
    k.reach("_r", V((x + .22, y + .16, z + .78)), (.6, -.3, -.8)).palm("_r", (-1, .15, .15), (0, .1, -1), own=False).fingers("_r", .10)
    k.reach("_l", k.root.matrix_world @ V((-.30, .42, .62)), (-.8, -.3, -.8)).fingers("_l", .4)
    c = crown(s)
    crowned(k, c)
    split(c, .3)
    left = [*kite(s, (x + .02, y + .30, z + .33), .50, 0), stick(s, [V((x - .30 - .13 * j, y + .5 + .04 * j, z + .03 + .02 * (j % 2))) for j in range(7)], .012, "f0667c", r1=.006)]
    hand = k.spot("hand_r") + V((-.08, .04, -.07))
    s.lamp(hand + V((0, .10, -.12)), "ffc860", 30, .06)
    dark = lambda a: ink.grade(a, expose=.80, contrast=1.14, tint="c8c4ff", sat=.95)
    p.back([k, c, *left], dark, come=(0, 0, 1.03))
    p.people(left, lambda a: ink.grade(a, expose=.95, tint="ffe8c8"), come=(0, 0, 1.02))
    p.people([k, c], dark, come=(0, 0, 1.02))
    # What he might make of it again: the outline of a child, and it doesn't come of itself.
    f = aged(s, "boy", x - .28, y + .12, z).look((x + .6, y + 4, 0))
    f.nod(-6, -16, 5)
    a = finish(s.shoot(p.w, p.h, only=[f]), outer=0, inner=0)[..., 3]
    edge = np.clip(ink.blur(a, 2.2 * p.fine) * 2 - ink.blur(a, 5 * p.fine) * 1.6, 0, 1) * (1 - .55 * a)
    p.painting(np.dstack([np.ones(a.shape + (3,), F) * ink.rgb("ffdf8c"), np.clip(edge * .75 + a * .10, 0, 1)]).astype(F), add=True, come=(0, 0, 1.02), alpha=(0, .8), when=(.35, 1.))
    p.glow("ffc64a", (hand, .16, .85), (V((x, y + .2, z + .7)), .24, .35), alpha=(.6, 1))
    p.glow("fff2c8", (hand, .05, .9))
    p.glow(GOLD, (c.root.matrix_world.translation, .08, .30))
    p.drift("mote", 40, "ffe0a0", .006, 3, come=(0, -.06, 1.05), add=True)


@scene("EndHoldOn", "again", "Capital")
def again(p, s):
    """Over his shoulder: the child laughs, hugs him, and is a little violet. What the child would see, we see: the crack in the crown runs on."""
    x, y = FLOOR
    z = s.ground(x, y)
    k = keel(guard(s, sword=False), x + .20, y, z).look((x - .7, y - 4, 0))
    p.eye(s, (x + .30, y + 2.0, z + 1.62), (x - .06, y - .3, z + 1.20), 42)
    s.without("OC_Crown")
    s.look = look(edge=.9, rim="e0c0ff")
    lit(s, "Capital", 60, 30, .9)
    k.nod(4, 12, 10)
    c = crown(s)
    crowned(k, c)
    f = aged(s, "boy", x - .20, y - .30, z + .16).look((x + .30, y + 4, 0))
    f.bow(6).nod(-4, 2, -16)
    f.reach("_l", k.spot("Head") + V((.10, .17, -.16)), (-.8, -.2, -.3)).fingers("_l", .15)
    f.reach("_r", k.spot("spine_03") + V((-.16, .22, -.02)), (.8, -.1, -.5)).fingers("_r", .15)
    for side, q in (("_r", 1), ("_l", -1)):
        k.reach(side, f.spot("spine_02") + V((.18 * -q, -.12, -.10 * (q > 0))), (.8 * q, 0, -.6)).fingers(side, .2)
    face_of(s, f, "laugh")
    p.back([k, c, f], lambda a: ink.grade(a, expose=.95, tint="ecdcff"), come=(0, 0, 1.05))
    p.people([f], lambda a: ink.grade(a, expose=1.06, sat=.85, tint="dcc0ff"), come=(0, 0, 1.03))
    p.people([k, c], lambda a: ink.grade(a, expose=.92, tint="ecdcff"), come=(0, 0, 1.03))
    p.people([c], ablaze, come=(0, 0, 1.03))
    m = c.root.matrix_world
    front = min(np.linspace(0, 2 * np.pi, 72), key=lambda a: (m @ V((np.sin(a) * .13, np.cos(a) * .13, 0)) - s.cam.matrix_world.translation).length)
    line = lambda a, low, high, lean, seed: [p.on(m @ V((np.sin(front + b) * .143, np.cos(front + b) * .143, e))) for b, e in zip(a + lean * np.linspace(0, 1, 7) + np.r_[0, np.random.default_rng(seed).uniform(-.05, .05, 5), 0], np.linspace(low, high, 7))]
    cracked(p, [line(-.12, -.030, .115, .16, 1)], .0050, None, (0, 0, 1.03))
    cracked(p, [line(-.05, .040, .150, .42, 2), line(.42, -.030, .110, -.16, 3)], .0046, (.45, .54), (0, 0, 1.03))
    p.glow("c08cff", (c.root.matrix_world.translation, .16, .45), when=(.45, .55))
    p.drift("splinter", 26, "e2c4ff", .012, 5)


# ---- the lives after it: faster, paler ---------------------------------------------------------------------------------------
class Small:
    """One small picture inside a panel, drawn like a panel of its own."""
    rest, fine = 1., 1.

    def __init__(self, w, h):
        self.w, self.h = w, h

    def eye(self, s, at, to, fov):
        self.s = s
        s.eye(at, to, fov)

    def on(self, q):
        return self.s.on_screen(q)[:2]


def faded(a, gone):
    """He as a memory of a memory: violet, then see-through, at last only his outline."""
    c, m = a[..., :3], a[..., 3:]
    g = c @ np.array([.3, .59, .11], F)
    lilac = ink.rgb("5a3a9a") * (1 - g[..., None]) + ink.rgb("e8d4ff") * g[..., None]
    c = c + (lilac - c) * min(1., gone * 1.35)
    body = m * (1 - .92 * gone ** 1.3)
    soft = ink.blur(np.ascontiguousarray(m[..., 0]), 1.1)
    edge = np.clip((soft * (1 - soft) * 4) ** 1.5, 0, 1)[..., None] * min(1., gone * 1.6)
    out = c * (1 - edge) + ink.rgb("e2c8ff") * edge
    return np.dstack([out, np.clip(np.maximum(body, edge * .9), 0, 1)]).astype(F)


def small_life(s, w, h, age, gone, cracks):
    """-> the picture without the king's cloth, and the cloth by itself"""
    from scenes import white
    b = Small(w, h)
    s.clear()
    at_throne(b, s)
    tone = by_day(s, age)
    k, c = seated(s)
    split(c, cracks)
    his, f = beside_him(s, age)
    thin = dict(outer=1.0, inner=.45, detail=.7)
    a = finish(s.shoot(w, h, behind=[k, c, *his]), bg="000000", brush=1.6, outer=.6, inner=.3, far=45, haze=s.haze)
    walls = [o for o in s.land if not o.hide_render and o.type == "MESH"]
    him = finish(s.shoot(w, h, only=his, holdout=walls), **thin)
    real = finish(s.shoot(w, h, only=his[1:] if f else his, holdout=walls), **thin) if len(his) > (1 if f else 0) else None
    a = ink.over(a, faded(him, gone if f else 0.))
    if real is not None and gone > .5:
        a = ink.over(a, real)                               # the kite is always the same kite
    shot = finish(s.shoot(w, h, only=[k, c], holdout=walls), **thin)
    a = tone(ink.over(a, shot)[..., :3])
    x, y = b.on(c.root.matrix_world.translation)
    a = ink.add(a, ink.light(w, h, "ffd27a", [(x, y, .20, .45 * (1 - .6 * cracks))]))
    a = ink.add(a, ink.light(w, h, "a24dff", [(x, y, .10 + .30 * cracks, .85 * cracks)]))
    a = a * (1 - .35 * gone) + a * ink.rgb("c4a4ff") * .35 * gone
    back = white(k)
    shot = s.shoot(w, h, only=[k], holdout=[*walls, c])
    back()
    cloth = ink.resize(np.ascontiguousarray(shot.rgba[..., 3]), w, h, "triangle")
    d = tone(finish(shot, **thin)[..., :3])
    d = d * (1 - .35 * gone) + d * ink.rgb("c4a4ff") * .35 * gone
    return np.clip(a, 0, 1), np.dstack([d, np.clip(cloth, 0, 1)])


def film(p, s, count, gones, cracks):
    """A row of small pictures in one panel, each in a border of its own; the row is laid from left to right. gones, cracks: from the first to the last."""
    from book import BONE, PAPER
    gap = round(p.h * .058)
    w, h = round((p.w - gap * (count - 1)) / count), p.h
    a, d = np.ones((p.h, p.w, 3), F) * ink.rgb(PAPER), np.zeros((p.h, p.w, 4), F)
    line = max(2, round(p.h * .010))
    for i in range(count):
        t = i / (count - 1)
        age = ("boy", "man", "old", None)[i % 4]
        life_ = (i // 4) / max(1, count // 4 - 1)
        gone = gones[0] + (gones[1] - gones[0]) * (life_ if count > 8 else t)
        pic, cloth = small_life(s, w - 2 * line, h - 2 * line, age, gone, cracks[0] + (cracks[1] - cracks[0]) * t)
        x = round(i * (p.w - w) / (count - 1))
        a[:, x:x + w] = ink.rgb(BONE) * .9
        a[line:h - line, x + line:x + w - line] = pic
        d[line:h - line, x + line:x + w - line] = cloth
    p.painting(np.dstack([a, np.ones(a.shape[:2] + (1,), F)]), come=(0, 0, 1.), when=(.0, .96))
    p.layers[-1]["drawn"] = True
    p.painting(d, come=(0, 0, 1.), when=(.0, .96), dye=1)
    p.layers[-1]["drawn"] = True


scene("EndHoldOn", "lives", "Capital")(lambda p, s: film(p, s, 8, (.20, .55), (.25, .55)))
scene("EndHoldOn", "faster", "Capital")(lambda p, s: film(p, s, 16, (.55, 1.), (.55, 1.)))


@scene("EndHoldOn", "bursts", "Roof")
def bursts(p, s):
    """The picture of the opening, with the mask in it: the crown can't bear anybody. Beside him the last of his friend is an outline, and that breaks too."""
    p.eye(s, (.55, -6.6, 1.45), (.25, 0, 1.96), 58)
    from opening import on_the_roof
    on_the_roof(s, .8)
    k = guard(s, sword=False).clip("Hit_Chest", share=.35).at(.27, 0, 0, yaw=176).bow(-16).nod(-14)
    head = k.spot("Head") + V((0, 0, .30))
    for side, x in (("_r", -1), ("_l", 1)):
        k.reach(side, head + V((x * .95, -.05, (-.34, -.24)[side == "_l"])), (.4 if side == "_r" else -.4, -.5, -1)).palm(side, (x, -.1, .45), (0, -1, .2), own=False).fingers(side, .05)
    s.lamp(head + V((0, -.5, .2)), "ffe2a0", 110, .1)
    q = np.random.default_rng(11)
    bits = []
    for i in range(9):
        a = np.pi * (1.10 - 1.20 * i / 8) + q.uniform(-.05, .05)
        far = q.uniform(1.0, 1.22)
        c = s.cast("Crown").show(f"Crown_{i + 1}")
        mid = middle(next(m for m in c.meshes if m.name.startswith(f"Crown_{i + 1}")))
        spot = head + V((np.cos(a) * far * 1.62, -q.uniform(.1, .8), np.sin(a) * far * .84 + .06))
        turn = Matrix.Rotation(a - np.pi / 2, 4, "Y").inverted() @ Matrix.Rotation(q.uniform(-.6, .6), 4, "X") @ Matrix.Rotation(np.arctan2(-mid.x, -mid.y), 4, "Z")
        c.root.matrix_world = Matrix.Translation(spot) @ turn @ Matrix.Scale(2.35, 4) @ Matrix.Translation(-mid)
        bits.append(c)
    bpy.context.view_layer.update()
    f = aged(s, "boy", 1.95, -.6, 0).look((.9, -6.6, 0), -10)
    f.nod(-4, -14, 5)
    f.reach("_l", f.root.matrix_world @ V((-.50, .10, 1.72)), (-.7, -.2, -1)).fingers("_l", .8)
    face_of(s, f)
    kites = kite(s, f.spot("hand_l") + V((.30, .1, .42)), .55)
    over = lambda a: ink.grade(a, tint="e2c8ff", expose=.98, sat=1.05)
    p.back([k, *bits, f, *kites], over, come=(0, 0, 1.08), sky=over_town(p, (.20, .30), .075))
    p.painting(ink.rays(p.w, p.h, "ffc552", p.on(head), range(0, 360, 14), .030, .70, .85, 2), add=True, come=(0, 0, 1.))
    p.glow("ffb63c", (head, .34, .75), alpha=(1, .5))
    p.glow("b070ff", (head + V((0, 0, .1)), .52, .40), alpha=(.2, 1))
    p.glow("fff3d2", (head + V((0, 0, .06)), .14, 1.))
    # Violet from both sides, over the roofs.
    roots = []
    for i, (w, r) in enumerate((([(-9, 6, -3), (-6.6, 4.6, 2.6), (-4.4, 3.6, 4.6), (-2.6, 2.8, 3.2)], .42), ([(9.5, 6, -3), (7.4, 4.8, 3.0), (5.2, 3.8, 5.0), (3.4, 3.0, 3.8)], .45), ([(-7, 2.5, -2), (-5.0, 2.0, 1.6), (-3.6, 1.6, 2.2), (-2.4, 1.2, 1.0)], .24), ([(7.6, 2.5, -2), (5.6, 2.0, 1.9), (4.2, 1.5, 2.4), (3.1, 1.1, 1.3)], .26))):
        roots += thorns(s, w, r, 60 + i)
    p.people(roots, lambda a: ink.grade(a, expose=1.0, sat=1.1), come=(0, -.10, 1.08), when=(.22, .60), land=False)
    p.glow("9a4dff", ((.06, .55), .30, .55), ((.95, .50), .30, .55), when=(.25, .65))
    # He was only an outline by now; and the outline goes with the crown.
    a = finish(s.shoot(p.w, p.h, only=[f]), outer=1.4 * p.fine, inner=.8 * p.fine)
    p.painting(faded(a, 1.), come=(0, 0, 1.02), alpha=(1, 0))
    p.people(kites, come=(0, 0, 1.02), end=(.03, .05, 1.02), land=False)
    p.people([k], come=(0, -.01, 1.02), outer=2.)
    p.glow("fff3d2", (head + V((0, 0, .10)), .055, 1.))
    p.people(bits, come=(0, 0, .55), after=lambda a: ink.grade(a ** .55, sat=1.5, tint="ffdc92", expose=1.12))
    p.drift("splinter", 60, "e2c4ff", .012, 9, come=(.05, -.02, .8))


def black(p, s=None):
    p.painting(np.zeros((p.h, p.w, 3), F) + ink.rgb("07050c"), come=(0, 0, 1.))


scene("EndHoldOn", "night")(black)


@scene("EndHoldOn", "stone", "Waking")
def stone(p, s):
    """The place in which one wakes when the game begins. The last light of the shards goes out in the grass."""
    from flight import GRAVE, upright
    from years import garden, MIST, VEIL
    p.eye(s, GRAVE[0], (.42, -1.6, .66), 54)
    garden(p, s)
    old = upright(s, True)
    x, y = .1, -.3
    z = s.ground(x, y)
    bits = []
    for i, (a, b, t) in enumerate(((-.55, .30, 10), (-.15, .85, 70), (.42, .25, 130), (.62, -.55, 200), (.0, -.15, 260))):
        c = s.cast("Crown").show(f"Crown_{(i * 2) % 9 + 1}")
        mid = middle(next(m for m in c.meshes if m.name.startswith(f"Crown_{(i * 2) % 9 + 1}")))
        c.root.matrix_world = Matrix.Translation(V((x + a, y + b, s.ground(x + a, y + b) + .07))) @ Matrix.Rotation(np.radians(t), 4, "Z") @ Matrix.Rotation(1.35, 4, "X") @ Matrix.Rotation(np.arctan2(-mid.x, -mid.y), 4, "Z") @ Matrix.Scale(1.5, 4) @ Matrix.Translation(-mid)
        bits.append(c)
    bpy.context.view_layer.update()
    p.back([*bits, *old], lambda a: ink.grade(VEIL(a), expose=.66), come=(0, 0, 1.05), haze=MIST, far=14)
    p.people(old, lambda a: ink.grade(a, expose=.66, tint="d8c8ff"), come=(0, 0, 1.04))
    p.people(bits, lambda a: ink.grade(a, expose=.75, sat=.6, tint="b9a4ff"), come=(0, 0, 1.04))
    p.people(bits, ablaze, come=(0, 0, 1.04), alpha=(1, 0))
    p.glow(GOLD, *((c.meshes and middle(next(m for m in c.meshes if not m.hide_render)), .09, .7) for c in bits), alpha=(1, 0))


@scene("EndHoldOn", "eyes")
def eyes(p, s):
    """The same window, black now; and in it, close up as on the last page of the opening, the eyes of a new mask."""
    g = guard(s, sword=False).clip("Guard_Idle", share=.3).at(0, 0, 0)
    h = g.spot("Head")
    p.eye(s, h + V((-.10, 1.25, .10)), h + V((0, .02, .08)), 27)
    s.sun(1.2, "b9a8ff", -62, 34)
    s.air("5a4aa0", .40)
    s.look = look(edge=1., rim="c8b0ff")
    g.nod(12)
    p.painting(np.zeros((p.h, p.w, 3), F) + ink.rgb("07050c"), come=(0, 0, 1.))
    g.paint(only=("cloth",)).paint(tint=(CLOAKS[0], 1., "MULTIPLY"), only=("cloth",)).paint(only=("echo", "light", "glow"), flat=lin("0c0814"), glow=.4)
    dim = lambda a: ink.grade(a, expose=.40, sat=.8, tint="c4b0ff", contrast=1.1)
    cut(p, [g], after=dim, come=(0, 0, 1.03), outer=2., when=(.10, .55))
    g.paint(only=("echo", "light", "glow"), flat=tuple(lin(AMBER)), glow=2.2)
    p.people([g], lambda a: ink.grade(a, expose=.46, sat=.85, tint="d8c4ff"), land=False, come=(0, 0, 1.03), outer=2., when=(.50, .62))
    m = g.matrix("Head") @ g.rig.data.bones["Head"].matrix_local.inverted()
    p.glow("ffffff", *((m @ V((.050 * q, .17, 1.545)), .13, .8) for q in (-1, 1)), when=(.50, .66), dye=1)


# ---- the crown in the earth --------------------------------------------------------------------------------------------------
# Who stands where, up to four, from the middle outwards; whoever is alone is in the middle. (needs, lacks, figure)
PARTY = ((1, 2, 0), (3, 0, 0), (2, 0, 1), (4, 0, 2), (8, 0, 3))
GX, GY = -12.2, -228.6                                      # before the young tree


def one_of(s, i, **how):
    """The first to the fourth of you, in a cloak that takes that player's colour."""
    g = guard(s, i % 2 == 1, **how)
    g.dye = i + 1
    return g


def party(p, s, place, among=(), after=None, come=(0, 0, 1.04), shade=True, first=None, **how):
    """
    Everybody who may be there, each as layers of their own, for one to four. place(i, alone) -> what stands there for that one, posed.
    among: what else is in the picture. first: draws the land, while nobody is there.
    """
    made = [(needs, lacks, place(i, lacks == 2)) for needs, lacks, i in PARTY]
    everybody = [f for *_, fs in made for f in fs]
    if first:
        there = absent(everybody)
        first()
        there()
    for needs, lacks, fs in made if shade else ():
        there = absent([f for f in everybody if f not in fs])
        p.who(needs, lacks).shade(fs, [*among, *[f for f in everybody if f not in fs]], come=how.get("ground", (0, 0, 1.05)))
        there()
    for needs, lacks, fs in sorted(made, key=lambda q: -bool(q[0] in (4, 8))):
        there = absent([f for f in everybody if f not in fs])
        p.who(needs, lacks).people(fs, after, come=come)
        there()
    p.who()
    return everybody


def by_the_tree(p, s):
    z = s.ground(GX, GY)
    p.eye(s, (GX + .3, GY + 6.4, z + 1.75), (GX, GY - 1.2, z + .98), 62)
    s.without("OC_Crown")
    return z


def pit(s, x, y, z, r=.62, high=.17, earth=("5a4034", "664a3b", "4d362d")):
    """A hole dug with hands: a ring of loose earth, and in it nothing but dark. -> the earth, the dark"""
    q = np.random.default_rng(3)
    clods = [ball(s, (x + np.cos(w) * r * k, y + np.sin(w) * r * .82 * k, z + high * .25), (c, c * .9, c * .62), earth[i % 3], 30 * i, 2, .12, i) for i, (w, k, c) in enumerate(zip(np.linspace(0, 6.283, 27)[:-1], q.uniform(1., 1.28, 26), q.uniform(.15, .26, 26)))]
    dark = sheet(s, "Pit", "120a10", [(x + np.cos(w) * r, y + np.sin(w) * r * .82, z + .035) for w in np.linspace(0, 6.283, 33)[:-1]])
    return clods, dark


@scene("EndLetGo", "laid", "Capital")
def laid(p, s):
    """Under the young tree: whoever is left kneels round the hole, and the crown goes into the earth."""
    z = by_the_tree(p, s)
    x, y = GX, GY
    lit(s, "Capital", 52, 26, .92)
    clods, dark = pit(s, x, y, z)
    c = crown(s).at(x, y - .02, z + .12, tip=12, lean=-4, size=1.75)
    things = [*clods, dark, c]

    def place(i, alone):
        q = (1, -1, 1, -1)[i]
        dx, dy = (0, -1.02) if alone else ((.98, -.18), (-.98, -.18), (2.15, -.62), (-2.15, -.62))[i]
        f = keel(one_of(s, i, sword=False), x + dx, y + dy, z)
        f.look((x + (0 if alone else dx * .12), y + (1.6 if alone else .75), 0)).bow(16 if i < 2 else 8).nod(12 if i < 2 else 16)
        if i < 2:
            for side, w in (("_r", 1), ("_l", -1)):
                goal = V((x + .40 * w * -1, y - .34, z + .34)) if alone else V((x + .50 * q, y + (.24 if w * q > 0 else -.30) * 1., z + .30))
                f.reach(side, goal, (.5 * w, -.3, -1)).fingers(side, .15)
        else:                                               # those outside have done their part: earth on their hands, heads down
            for side, w in (("_r", 1), ("_l", -1)):
                f.reach(side, f.root.matrix_world @ V((.16 * w, .52, .70)), (.6 * w, -.4, -1)).fingers(side, .5)
        return [slung(s, f)]
    tone = lambda a: ink.grade(a, tint="ffe6d8", contrast=1.06, expose=.98)
    party(p, s, place, things, tone, first=lambda: p.back(things, tone, come=(0, 0, 1.05)))
    p.people(things, lambda a: ink.grade(a, sat=1.1, expose=1.02, tint="ffe6d8"), come=(0, 0, 1.04))
    p.people([c], ablaze, come=(0, 0, 1.04), alpha=(1, .55))
    p.glow(GOLD, ((x, y, z + .30), .13, .7), alpha=(1, .45))
    p.drift("petal", 22, "ffe2d0", .007, 3)


@scene("EndLetGo", "stirs", "Capital")
def stirs(p, s):
    """From above into the hole. Something feels for it, from all sides at once."""
    z = s.ground(GX, GY)
    x, y = GX, GY
    p.eye(s, (x + .35, y + 1.75, z + 2.15), (x, y - .02, z + .02), 46)
    s.without("OC_Crown", "OC_IsleRoots")
    lit(s, "Capital", 60, 30, .62, .8)
    s.look = look(edge=.7, rim="c9a4ff")
    clods, dark = pit(s, x, y, z, .74)
    c = crown(s).at(x, y - .02, z + .08, tip=14, lean=-6, size=1.9)
    q, first, then = np.random.default_rng(4), [], []
    for k in range(11):
        w = 6.283 * k / 11 + q.uniform(-.15, .15)
        way = lambda r, h, t=0.: V((x + np.cos(w + t) * r, y + np.sin(w + t) * r * .85, z + h))
        long = q.uniform(.24, .38)
        out = first if k % 2 else then
        out += thorns(s, [way(.86, -.05), way(.66, .26), way(long + .12, .34, .18), way(long, .16, .30)], .052, 30 + k)
    tone = lambda a: ink.grade(a, expose=.74, tint="d8c4ff", contrast=1.15)
    there = absent([*first, *then])
    p.back([*clods, dark, c], tone, come=(0, 0, 1.05))
    p.people([*clods, dark], tone, come=(0, 0, 1.04), land=False)
    p.people([c], lambda a: ablaze(a) * .92, come=(0, 0, 1.04), land=False)
    there()
    p.glow(GOLD, ((x, y, z + .2), .26, .60), alpha=(1, .4))
    p.people([*first], lambda a: ink.grade(a, expose=.95), come=(0, 0, 1.10), when=(.10, .45), land=False)
    p.people([*first, *then], lambda a: ink.grade(a, expose=.92), come=(0, 0, 1.10), when=(.50, .85), land=False)
    p.glow(DEEP, ((x, y, z + .1), .40, .45), alpha=(.2, 1))


def wave(s, seed=3):
    """The tangle as a sea, seen from the side: one wave of roots, higher than a house, that already hangs over whoever stands before it."""
    q, back, front = np.random.default_rng(seed), [], []
    for i in range(26):
        y = -6.5 + 9.0 * i / 25                             # from far to near
        k = 1 + .10 * np.sin(i * 1.3) + q.uniform(-.06, .06)
        far = q.uniform(-.5, .5)
        tip = q.uniform(-.9, .7)
        path = [(-15.5, y, -.6), (-11.0, y, .5 * k), (-7.4, y, 2.3 * k), (-4.9 + far, y, 5.2 * k), (-2.6 + far, y, 7.6 * k), (.5 + far, y, 8.5 * k), (3.0 + tip, y, 7.4 * k), (3.9 + tip, y, 5.9 * k), (3.3 + tip, y, 5.0 * k)]
        out = thorns(s, path, q.uniform(.40, .62), seed * 100 + i, ("4a2a86", "5b2f9e", "3b2272", "6a3cb4")[i % 4])
        for j in range(2):                                  # its foam: fingers that reach down out of the edge
            x0, z0 = 1.6 + tip + j * 1.2, (8.0 - .7 * j) * k
            out += thorns(s, [(x0 - .8, y + .2, z0 - .2), (x0 + .7, y + .3, z0 + .15), (x0 + 1.5 + .3 * j, y + .35, z0 - .9), (x0 + 1.25, y + .4, z0 - 1.9 - .5 * q.uniform(0, 1))], q.uniform(.14, .24), seed * 300 + 2 * i + j, ("7a4cc8", "5b2f9e")[j])
        (front if y > 1.4 else back).extend(out)
    for i in range(12):                                     # what runs before it over the ground
        y = -5 + 7.5 * i / 11
        back.extend(thorns(s, [(-8.5, y, -.9), (-6, y, .35), (-3.6, y + .2, q.uniform(.5, 1.3)), (-1.4, y, q.uniform(.2, .8)), (.6 + q.uniform(-.4, 1.6), y, .03)], q.uniform(.13, .24), seed * 200 + i))
    return back, front


@scene("EndLetGo", "rises")
def rises(p, s):
    """Small, side by side, at the foot of it; and the whole tangle stands up like a sea, and hangs over them."""
    p.eye(s, (.2, 17.5, 1.7), (-.9, 0, 3.75), 74)
    s.look = look(edge=1., rim="d8b8ff")
    s.air("5a46a4", .62)
    s.sun(2.2, "d2b0ff", -118, 34)
    ground = sheet(s, "Ground", "2a2146", [(-70, 12, 0), (70, 12, 0), (70, -60, 0), (-70, -60, 0)])
    back, front = wave(s)
    a = finish(s.shoot(p.w, p.h, only=[ground, *back, *front]), outer=1.5 * p.fine, inner=.6 * p.fine, haze=("7a50c4", .55, 18, 30))
    a = ink.over(sky(p, "c79aff", "3a1f72", "e6d0ff", .55, .62, 6), a)
    p.painting(ink.grade(a, expose=.92, contrast=1.14), come=(-.03, 0, 1.03))
    p.glow("e4c8ff", ((9.5, -14, 3.2), .30, .50), alpha=(.6, 1))
    s.land = [ground]

    def place(i, alone):
        dx, dy = (4.6, 0) if alone else ((4.05, .5), (5.25, .2), (2.85, 0.), (6.45, -.1))[i]
        f = one_of(s, i, sword=False).clip("Guard_Idle", share=(.2, .6, .4, .8)[i]).at(dx, dy, 0)
        f.look((dx - 6, dy - (1.2, .4, 1.8, .2)[i], 0), 0).bow(-7).nod(-20)
        for side, w in (("_r", 1), ("_l", -1)):
            f.reach(side, f.root.matrix_world @ V((.42 * w, -.06, .86 + .10 * (i % 2))), (.8 * w, -.6, .1)).fingers(side, .2)
        return [slung(s, f)]
    party(p, s, place, after=lambda a: ink.grade(a, expose=1.25, contrast=1.05, tint="f0e6ff"), come=(0, 0, 1.03), shade=False)
    s.land = []
    p.drift("splinter", 60, "e8d0ff", .010, 7, come=(.08, .03, 1.08))


def swallowed(s, places, seed, k=1., colour="5b2f9e"):
    return [o for i, (w, r) in enumerate(places) for o in thorns(s, w, r * k, seed + i, colour)]


@scene("EndLetGo", "fields", "Waking")
def fields(p, s):
    """The village of the first pages, a fifth time. Nobody is there any more to run away."""
    from years import season, ROOTS
    p.eye(s, (-13, -121.0, 3.0), (-13.2, -133.0, .95), 60)
    lit(s, "Waking", 62, 24, .7, .8)
    season(s, "spring")
    s.without("WK_CottageRoof")
    big = [([(-5.5, -128, -.6), (-7.2, -126.6, 3.6), (-9.6, -126.0, 4.4), (-11.4, -126.4, 2.2), (-11.9, -127.0, .1)], .34), ([(-21.5, -127, -.6), (-19.6, -126.0, 3.8), (-17.0, -125.6, 4.2), (-15.0, -126.2, 1.8), (-14.6, -126.8, .1)], .34),
           ([(-24, -139, 0), (-21.5, -136, 7.0), (-17.5, -134, 7.8), (-14.5, -132.6, 4.6), (-13.2, -131.8, .4)], .46), ([(-4, -140, 0), (-7.4, -137, 6.4), (-10.6, -134.6, 6.0), (-12.8, -133.0, 2.8)], .42), ([(-14, -150, 0), (-13.4, -146, 9.4), (-12.4, -141, 10.2), (-13.0, -137, 6.2), (-13.4, -135, 2.4)], .52),
           ([(-26, -150, 0), (-24, -146, 11), (-20, -142, 12), (-17, -139, 8)], .55), ([(-1, -150, 0), (-4, -146, 10), (-7, -142, 11.5), (-9.5, -139, 7.5)], .55)]
    roots = swallowed(s, [*((w, r * 1.3) for w, r in ROOTS), *big], 40)
    p.back(roots, lambda a: ink.grade(a, sat=.75, contrast=1.18, expose=.62, tint="b494ff"), come=(0, 0, 1.03))
    p.glow(DEEP, ((-13.5, -136, 3.0), .42, .55))
    p.people(roots, lambda a: ink.grade(a, expose=.98, sat=1.05), come=(0, -.05, 1.04), outer=1.5)
    p.drift("splinter", 34, "e0b8ff", .014, 9)


@scene("EndLetGo", "city", "Capital")
def city(p, s):
    p.eye(s, (0, -150, 15), (0, -232, 25), 56)
    s.without("OC_Crown", "OC_Shard")
    lit(s, "Capital", 60, 24, .62, .72)
    ways = [([(-26, -170, -8), (-22, -176, 16), (-12, -186, 30), (-2, -198, 24), (2, -206, 10)], 2.2), ([(28, -168, -8), (24, -176, 20), (14, -188, 34), (5, -200, 28), (3, -212, 14)], 2.4), ([(-40, -200, 0), (-32, -208, 34), (-18, -216, 46), (-6, -224, 36), (0, -230, 20)], 3.0),
            ([(42, -205, 0), (34, -212, 38), (20, -220, 50), (8, -228, 40), (4, -236, 24)], 3.0), ([(-12, -166, -4), (-8, -172, 10), (0, -180, 13), (8, -186, 8), (12, -192, 0)], 1.2), ([(14, -164, -4), (9, -170, 8), (3, -176, 9), (-4, -181, 5)], 1.0),
            ([(-60, -240, 0), (-46, -246, 48), (-26, -250, 64), (-8, -252, 52)], 3.6), ([(60, -240, 0), (48, -246, 52), (28, -250, 68), (10, -252, 56)], 3.6),
            ([(-30, -182, -6), (-25, -186, 24), (-16, -190, 34), (-9, -193, 24), (-7, -196, 10)], 1.7), ([(31, -180, -6), (27, -186, 26), (18, -190, 38), (11, -194, 28), (8, -197, 11)], 1.8), ([(-34, -176, -6), (-24, -180, 6), (-14, -184, 13), (-4, -188, 12), (4, -190, 3)], 1.5), ([(36, -178, -6), (26, -182, 8), (17, -186, 14), (8, -190, 11), (1, -192, 2)], 1.4)]
    roots = swallowed(s, ways, 70)
    p.back(roots, lambda a: ink.grade(a, expose=.80, sat=.85, contrast=1.28, tint="c0a0ff"), come=(0, 0, 1.03))
    p.glow(GOLD, ((0, -226, 12), .12, .9), ((0, -226, 12), .04, .9), alpha=(1, .25))
    p.glow(DEEP, ((0, -230, 26), .42, .30))
    p.people(roots, lambda a: ink.grade(a, expose=.62, tint="d0b0ff"), come=(0, -.05, 1.05), outer=1.5, land=False)
    p.drift("splinter", 40, "d7b6ff", .011, 4)


@scene("EndLetGo", "land")
def whole_land(p, s):
    """The first picture of all, and nobody holds his arms round it. From all sides, over all of it, to the last gold in the middle."""
    dusk = dict(sky=("6a3fae", "1c0f3c", "8a5ad0"), sun=(1.5, "d8b8ff"), air=("7458c4", .75), tint="d0b4ff", expose=.86)
    dark = dict(sky=("3a1f6c", "0d0720", "5a3494"), sun=(1.0, "b894ff"), air=("5a42a4", .62), tint="b490ff", expose=.70)

    def map_(s, n=3):
        m = s.cast("Map").show("Map_Sheet", *(f"Map_{k}" for k in ("Coast", "Pans", "Wood", "March", "Pass", "Forge", "Fen", "Capital", "Valley")), *(f"Map_{k}_{i + 1}" for i in range(n) for k in ("Tangle", "Stain")))
        return m.at(0, 0, 0, size=12.)

    def over(reach, n, r):
        def make(s):
            q, out = np.random.default_rng(12), []
            for i in range(n):
                w = 6.283 * i / n + q.uniform(-.12, .12)
                end = reach * q.uniform(.8, 1.25)
                at = lambda t, h, turn: V((np.cos(w + turn) * 13.4 * t, .24 + np.sin(w + turn) * 9.6 * t, h))
                t = np.linspace(1.12, end, 5)
                out += thorns(s, [at(a, h, .10 * np.sin(j * 1.7 + i)) for j, (a, h) in enumerate(zip(t, (0, 2.1, 1.3, 1.7, .25)))], r * q.uniform(.8, 1.2), 300 + i, ("4a2a86", "5b2f9e", "3b2272")[i % 3])
            return out
        return make
    a, *_ = realm(p, s, 2.3, valley=LOST, how=dusk, map_=map_, plain="6a4ea8", more=over(.74, 26, .22))
    p.painting(a, come=(0, 0, 1.03))
    a, *_ = realm(p, s, 2.95, valley=2.95, how=dark, map_=lambda s: map_(s, 4), plain="4a3488", more=lambda s: [*over(.74, 26, .26)(s), *over(.34, 24, .24)(s)])
    p.painting(a, come=(0, 0, 1.03), when=(.25, .60))
    mid = on_land((.02, .02), 1.0)
    p.glow(GOLD, (mid, .07, .9), alpha=(1, .55))
    p.drift("splinter", 50, "c8a0ff", .007, 4, come=(0, -.05, 1.06))


@scene("EndLetGo", "black")
def last_gold(p, s):
    """Nothing but roots, closed like fingers, and between them the last gold. It goes out. Then there is nothing."""
    p.eye(s, (0, -6.4, 1.6), (0, 0, .42), 50)
    s.look = look(edge=.9, rim="8a5ad0")
    s.air("3a2a70", .40)
    s.sun(.5, "a884ff", -60, 40)
    c = crown(s).at(0, .2, -.35, tip=-16, lean=6, size=4.2)
    s.lamp((0, -.3, .4), "ffc860", 90, .2)
    q, roots = np.random.default_rng(8), []
    for k in range(20):                                     # under and behind it
        side = 1 if k % 2 else -1
        y = -.2 + 2.4 * (k // 2) / 9
        roots += thorns(s, [(side * 6.4, y * 1.3, -1.4), (side * 3.4, y, .7 + q.uniform(-.3, .5)), (side * 1.3, y + .5, .9 + q.uniform(-.2, .5)), (-side * q.uniform(.6, 2.2), y + .6, q.uniform(.2, .9))], q.uniform(.26, .40), 500 + k, ("3b2272", "4a2a86", "2d1a58")[k % 3])
    for k, (x0, z0, x1, z1, x2, z2, r) in enumerate(((-4.2, 1.7, -1.5, 1.45, .55, .62, .27), (4.2, 1.9, 1.6, 1.55, -.35, .95, .25), (-4.4, .5, -1.7, .75, .30, .16, .25), (4.4, .3, 1.7, .55, -.60, .02, .28), (-3.8, -1.3, -1.5, -.25, .65, -.22, .24), (3.8, -1.4, 1.3, -.35, -.25, -.40, .24), (-1.9, 2.9, -.95, 1.9, -.75, .70, .20), (1.5, 3.0, .95, 2.0, .95, .55, .20))):
        roots += thorns(s, [(x0, -1.2, z0), (x1, -1.75, z1), ((x1 + x2) / 2, -1.85, (z1 + z2) / 2 + .12), (x2, -1.55, z2)], r, 560 + k, ("4a2a86", "5b2f9e")[k % 2])
    a = finish(s.shoot(p.w, p.h, only=[c, *roots]), bg="0a0614", outer=1.8 * p.fine, inner=.8 * p.fine)
    a = ink.grade(a, expose=.80, contrast=1.2)
    yy, xx = np.mgrid[0:p.h, 0:p.w].astype(F)
    far = np.hypot((xx / p.w - .5) / .46, (yy / p.h - .5) / .46)
    a = a * np.clip(1.15 - far, 0, 1)[..., None] ** 1.2
    p.painting(a, come=(0, 0, 1.06))
    p.glow(GOLD, ((.5, .50), .12, .55), alpha=(1, 0))
    black(p)
    p.layers[-1].update(when=(.22, .52))
    p.painting(ink.light(p.w // 2, p.h // 2, "ffd873", [(.5, .5, .012, 1.), (.5, .5, .045, .5)]), add=True, come=(0, 0, 1.), when=(.22, .50), alpha=(1, 0))


# ---- what was under it ---------------------------------------------------------------------------------------------------------
@scene("EndForest", "shoot")
def shoot(p, s):
    """Black, for a long time. Then something green."""
    black(p)
    p.eye(s, (0, -2.1, .42), (0, 0, .30), 50)
    s.look = look(edge=1., rim="e8ffb0")
    s.air("3c5a3a", .5)
    s.lamp((-.6, -.9, 1.4), "d8ff9a", 26, .1)
    s.lamp((.0, .10, .02), "e8ff9a", 1.2, .03)
    skin = [o for i, (w, r) in enumerate((([(-1.9, .1, -.30), (-1.0, .0, .02), (-.35, .02, .05), (-.05, .0, -.04)], .16), ([(2.0, .2, -.34), (1.1, .05, .0), (.40, .02, .06), (.06, .0, -.05)], .17), ([(-1.3, -.5, -.36), (-.5, -.35, -.05), (.3, -.32, -.03), (1.2, -.5, -.34)], .12))) for o in thorns(s, w, r, 20 + i, "2c1a50", "4a2a86")]
    a = finish(s.shoot(p.w, p.h, only=skin), outer=1.4 * p.fine, inner=.7 * p.fine)
    fade = np.clip(1.1 - np.abs(np.linspace(-1, 1, p.w)) * 3.2, 0, 1)[None, :, None]
    a[..., :3] = ink.grade(a[..., :3], expose=.6)
    a[..., 3:] *= fade
    p.painting(a, come=(0, 0, 1.), when=(.05, .5))
    q = np.random.default_rng(1)
    for i, (h, leaf, when) in enumerate(((.10, .05, (.14, .22)), (.21, .11, (.30, .40)), (.33, .17, (.50, .64)))):
        stem = [V((.03 * np.sin(k * .5) * h * 3, 0, h * k / 6)) for k in range(7)]
        parts = [stick(s, stem, .013, "9fdc62", r1=.008)]
        top = stem[-1]
        for side in (-1, 1):
            b = lambda u, v: top + V((side * leaf * u, -.02 * u, leaf * v))
            curve = [(0, 0), (.12, .20), (.34, .40), (.62, .52), (.92, .53), (1.18, .44), (1.42, .24)]
            low = [(1.12, .10), (.82, .00), (.50, -.05), (.22, -.03)]
            rib = [(.25, .09), (.55, .20), (.85, .26), (1.15, .27)]
            parts.append(sheet(s, "Leaf", "c4f584", [*(b(u, v) for u, v in curve), *(b(u, v) for u, v in rib[::-1])]))
            parts.append(sheet(s, "Leaf", "8fd45a", [b(0, 0), *(b(u, v) for u, v in rib), b(1.42, .24), *(b(u, v) for u, v in low)]))
        shot = finish(s.shoot(p.w, p.h, only=parts, holdout=skin), outer=1.2 * p.fine, inner=.5 * p.fine)
        p.painting(shot, come=(0, 0, 1.), when=when)
        for o in parts:
            o.hide_render = True
    p.glow("d8ff8a", ((0, 0, .20), .10, .40), ((0, 0, .02), .05, .6), when=(.12, .6))


def forest(s, seed=2, clear=2.6):
    """Trees to all sides of a clearing before the camera, which looks along +y."""
    q, out = np.random.default_rng(seed), []
    for i in range(46):
        y = 7 + 44 * (i / 46) ** 1.15
        x = q.uniform(-1, 1) * (y * .85 + 2)
        if abs(x) < clear * (1 - y / 70) + 1.0:
            x = np.copysign(clear + 1.2 + q.uniform(0, 3), x)
        out += tree(s, x, y, q.uniform(5.5, 9.5), seed * 10 + i, SPRING_[i % 3], z=0.)
    return out


SPRING_ = (("4f8f4a", "6fae52", "8cc45c"), ("5c9c4c", "8cc45c", "a9d46c"), ("5c9c4c", "f0a8c4", "f7c6d8"))


@scene("EndForest", "seed")
def seed(p, s):
    """The roots were a shell. It breaks open as a seed does, and in it, already grown, stands a forest full of light."""
    from green import bird, deer, grass
    p.eye(s, (0, -9.0, 2.3), (0, 0, 2.55), 58)
    s.look = look(edge=.8, rim="fff2b0")
    s.air("d8e8c0", .9)
    s.sun(3.2, "fff0b8", 168, 48)
    meadow = [sheet(s, "Meadow", "8cc45c", [(-60, -4, 0), (60, -4, 0), (60, 70, 0), (-60, 70, 0)])]
    wood = forest(s)
    blooms = [*flowers(s, 0, .6, 3.4, 1.6, 40, 3, z=0.), *grass(s, 0, .4, 4.2, 2.2, 90, 2, z=0.)]
    d = deer(s, -.35, 3.4, 1.18, -58, 0.)
    fawn = deer(s, 1.35, 4.2, .66, 205, 0., False, "c08a58", .75)
    birds = [o for i, (a, r) in enumerate((((-1.5, 6, 4.9), .34), ((.9, 7, 5.5), .30), ((1.7, 5, 4.3), .32), ((.2, 9, 6.4), .36))) for o in bird(s, a, r, 30 + 40 * i, up=(.2, .9, .5, .8)[i])]
    from inkkit import smooth
    yy, xx = np.mgrid[0:p.h, 0:p.w].astype(F)
    d0 = np.hypot((xx / p.w - .5) * 1.0, (yy / p.h - .42) * p.h / p.w)
    t = np.clip(d0 / .34, 0, 1)[..., None]
    heaven = ink.rgb("fffbe0") * (1 - t) + ink.rgb("a9d878") * t
    a = finish(s.shoot(p.w, p.h, only=[*meadow, *wood]), brush=2.4 * p.fine, outer=1.2 * p.fine, inner=.5 * p.fine, haze=("f2f4b4", .92, 9, 40), far=40)
    p.painting(ink.over(heaven.astype(F), a), come=(0, 0, .86), end=(0, 0, .90))
    p.painting(ink.rays(p.w, p.h, "fff6c0", (.5, .36), range(4, 364, 17), .05, .9, .38, 7), add=True, come=(0, 0, .9), end=(0, 0, .9))
    a = finish(s.shoot(p.w, p.h, only=[*blooms, *d, *fawn, *birds], holdout=wood), outer=1.5 * p.fine, inner=.6 * p.fine)
    p.painting(a, come=(0, 0, .88), end=(0, 0, .93))
    p.glow("fffbd8", ((0, 6, 3.4), .20, .45), come=(0, 0, .9))
    for o in [*meadow, *wood, *blooms, *d, *fawn, *birds]:
        o.hide_render = True
    # The shell, near before one's eyes: outside violet and thorned, and where it is broken as green as wood under its bark.
    q = np.random.default_rng(5)
    zs = np.linspace(-1.4, 6.5, 25)
    u = (zs + .35) / 5.75
    gap = 2.35 * np.sin(np.pi * np.clip(u, 0, 1)) ** .80
    s.lamp((0, 1.5, 2.6), "f4ffb0", 900, .6)
    s.lamp((0, -7.5, 4.0), "9a6cff", 260, .5)
    for side in (-1, 1):
        jag = np.interp(np.arange(25), np.arange(25), q.normal(0, .07, 25))
        for i in q.choice(np.arange(3, 22), 6, replace=False):  # here and there a long splinter, as wood breaks
            jag[i] -= q.uniform(.22, .55)
        edge = np.maximum(gap + jag * np.minimum(1, gap), 0)
        row = lambda add, y: [(side * (e + add), y, z) for e, z in zip(edge, zs)]
        rows = [row(.05, -.75), row(.0, -1.35), [(side * (g + .34 + .10 * np.sin(i * 1.7)), -1.75, z) for i, (g, z) in enumerate(zip(gap, zs))], [(side * (g + 1.4), -1.9, z) for g, z in zip(gap, zs)], [(side * (g + 3.6), -1.7, z) for g, z in zip(gap, zs)], [(side * (g + 9.), -.8, z) for g, z in zip(gap, zs)]]
        n = len(zs)
        parts = []
        for (a_, b_), colour in zip(zip(rows, rows[1:]), ("b4e86a", "d8f490", "4a2a86", "3b2272", "2d1a58")):
            data = bpy.data.meshes.new("Shell")
            data.from_pydata([*a_, *b_], [], [(i, i + 1, n + i + 1, n + i) for i in range(n - 1)])
            m = bpy.data.materials.new("Shell")
            data.materials.append(toon(m, s.look, lin(colour), glow=1. if colour in ("b4e86a", "d8f490") else 0.))
            parts.append(s.link(bpy.data.objects.new("Shell", data)))
        for j in range(9):
            add = .62 + j * .62
            line = [(side * (gap[i] * (1 - .05 * j) + add + .10 * np.sin(i * 1.1 + j * 2)), -2.0 - .16 * np.sin(i * .8 + j), zs[i]) for i in range(0, 25, 3)]
            parts += thorns(s, line if j % 2 else line[::-1], .26 - .012 * j, 700 + j + 20 * (side > 0), ("5b2f9e", "4a2a86", "3b2272")[j % 3], "8a4dff")
        shot = finish(s.shoot(p.w, p.h, only=parts), outer=2.2 * p.fine, inner=.9 * p.fine)
        dim = np.clip(1.25 - np.abs(np.linspace(-1, 1, p.w)) * 1.05, .22, 1)[None, :, None]
        shot[..., :3] *= dim
        p.painting(shot, come=(-side * .145, 0, 1.0), end=(0, 0, 1.0))
        for o in parts:
            o.hide_render = True
    p.glow("f6ffc0", ((0, 0, 2.6), .26, .55), alpha=(1, .35), come=(0, 0, 1.))
    p.drift("petal", 34, "ffd6e4", .008, 4, come=(0, .05, .8))
    p.drift("mote", 60, "f4ffb0", .005, 8, add=True, come=(0, .06, .85))


@scene("EndForest", "grown", "Waking")
def grown(p, s):
    """The village once more, the sixth time. Where the people stood, animals stand; and the walls are only what the forest grows on."""
    from green import bird, deer, great_tree, overgrown
    from years import LIFE
    p.eye(s, (-13, -121.0, 3.0), (-13.2, -133.0, .95), 60)
    lit(s, "Waking", 58, 40, 1.15)
    s.air("cfe0f4", .95)
    s.without("WK_CottageRoof", "WK_WestRoof")
    overgrown(s, "Waking", .95)
    s.look = look(edge=.7, rim="fff2c0")
    g = lambda i: (LIFE[i][2], LIFE[i][3])
    animals = [*deer(s, *g(2), 1.05, -40), *deer(s, g(2)[0] - 1.5, g(2)[1] - 1.7, .8, 20, None, False, "c08a58", .8), *hare(s, -12.75, -127.9, 1.35, 60), *hare(s, -11.75, -128.5, 1.2, 170)]
    trees = [*great_tree(s, -19.8, -136.5, 0, 9.5, .42, 3, count=20, crown=.8), *great_tree(s, -7.2, -136.0, 0, 8.6, .38, 5, count=18, crown=.8, blossom=("f0a8c4", "f7c6d8")), *tree(s, -11.4, -139.5, 6.6, 8), *tree(s, -15.2, -141, 7.4, 9, SPRING_[2])]
    blooms = [*flowers(s, -13.4, -125.4, 2.6, .8, 44, 4), *flowers(s, -14.6, -129.6, 3.4, 1.0, 34, 5)]
    birds = [o for i, (a, r) in enumerate((((-12.6, -130, 4.0), .30), ((-14.6, -131, 4.6), .26), ((-10.6, -132, 3.8), .26))) for o in bird(s, a, r, 200 - 50 * i, up=(.8, .3, .6)[i])]
    tone = lambda a: ink.grade(a, sat=1.14, contrast=1.05, expose=1.04, tint="fff8e0")
    p.back([*animals, *trees, *blooms, *birds], tone, come=(0, 0, 1.), sky=sky(p, "e8f2d8", "7fb4ea", "ffffff", .8, .5, 4))
    p.people(trees, tone, come=(0, 0, 1.), outer=1.3)
    p.glow("fff0b0", ((.30, .20), .40, .30))
    p.people([*animals, *birds], tone, come=(0, 0, 1.), outer=1.4)
    p.people(blooms, tone, come=(0, 0, 1.), outer=.8, inner=.18)
    p.drift("petal", 26, "ffd0e0", .012, 6)


def inside(x, y, line):
    """Whether a place of the map lies within a closed line."""
    a, b = line, np.roll(line, -1, 0)
    hit = ((a[:, 1] > y) != (b[:, 1] > y)) & (x < a[:, 0] + (y - a[:, 1]) * (b[:, 0] - a[:, 0]) / np.where(b[:, 1] == a[:, 1], 1e-9, b[:, 1] - a[:, 1]))
    return bool(hit.sum() % 2)


def green_land(s):
    """The land of the king's map before there was a king: no paper, no borders, no houses; coast, rivers, hills and woods, and the young tree grown."""
    from journey import PLACES
    from opening import _bow
    edge = _bow([(-.62, -.40), (-.56, -.20), (-.68, .02), (-.66, .22), (-.50, .42), (-.24, .50), (.04, .53), (.30, .50), (.55, .43), (.68, .22), (.66, .02), (.72, -.16), (.60, -.34), (.34, -.44), (.12, -.52), (-.16, -.50), (-.40, -.42), (-.62, -.40)], 160)[:-1]
    q, out = np.random.default_rng(6), []
    at = lambda x, y, z=0.: V((x * 12, y * 12, z))
    rough = edge * (1 + .018 * np.sin(np.arange(159) * .9))[:, None]
    for name, colour, k, z in (("Shallow", "9ad6d8", 1.12, .0), ("Foam", "eefaf4", 1.055, .02), ("Sand", "f2dfb2", 1.03, .05), ("Green", "8cc45a", .985, .09)):
        out.append(sheet(s, name, colour, [at(x * k, y * k, z) for x, y in rough]))

    def patch(x, y, r, colour, z, flat=.62):
        w = np.linspace(0, 6.283, 25)[:-1]
        k = 1 + .16 * np.sin(w * 3 + x * 20) + .10 * np.sin(w * 5 + y * 30)
        out.append(sheet(s, "Patch", colour, [at(x + np.cos(a) * r * b, y + np.sin(a) * r * flat * b, z) for a, b in zip(w, k)]))
    for i in range(70):
        x, y, r = q.uniform(-.62, .64), q.uniform(-.44, .46), q.uniform(.03, .10)
        if inside(x * 1.13, y * 1.18, edge):
            patch(x, y, r, ("a4d468", "7ab44c", "b9de7a", "f2b8d0", "f6dc7c", "93cc5e", "cdb0e8")[i % 7], .10 + .0012 * i)
    for path in (((-.02, .30), (-.09, .20), (-.05, .12), (-.12, .02), (-.10, -.10), (-.05, -.20), (-.10, -.30), (-.06, -.40), (-.10, -.53)), ((.30, .32), (.27, .20), (.33, .08), (.44, -.02), (.52, -.10), (.74, -.13))):
        line = _bow(path, 40)
        for a, b in zip(line, line[1:]):
            d = (b - a) / np.hypot(*(b - a))
            n = np.array((-d[1], d[0])) * .012
            out.append(sheet(s, "River", "7cc4dc", [at(*(a - n), .20), at(*(b - n), .20), at(*(b + n), .20), at(*(a + n), .20)]))
    fx, fy = PLACES["Fen"]
    patch(fx, fy, .115, "6fb6dc", .21), patch(fx, fy, .085, "8ed0e8", .215)

    def cone(x, y, r, h, colour, z=.08):
        out.append(stick(s, [at(x, y, z), at(x, y, z + h)], r, colour, r1=.004))
    for x, y, r, h in ((-.15, .435, .62, 1.05), (-.09, .45, .78, 1.55), (-.02, .44, .60, 1.0), (.14, .41, .62, 1.15), (.20, .395, .46, .75), (.08, .44, .5, .8)):
        cone(x, y, r, h, "8f9ab0")
        cone(x, y, r * .42, h * .43, "ffffff", .08 + h * .60)
    x, y = PLACES["Forge"]
    out.append(stick(s, [at(x, y + .04, .08), at(x, y + .04, 1.05)], 1.05, "9a7a5c", r1=.42)), cone(x - .05, y - .02, .4, .5, "8cb45a"), cone(x + .07, y - .02, .36, .42, "7ea650")
    taken = [(PLACES["Fen"], .14), (PLACES["Forge"], .12), ((.02, .02), .15), ((-.03, .44), .16), ((.17, .40), .10)]
    n = 0
    while n < 330:
        x, y = q.uniform(-.66, .68), q.uniform(-.50, .50)
        thick = np.sin(x * 9 + 2) * np.cos(y * 8 + x * 4) + q.uniform(-.6, .6)
        if thick < .10 or not inside(x * 1.06, y * 1.08, edge) or any(np.hypot(x - c[0], (y - c[1]) * 1.2) < r for c, r in taken):
            n += .25
            continue
        n += 1
        k = q.uniform(.7, 1.3)
        if (int(x * 7 + 50) + int(y * 6 + 50)) % 3 == 0:
            out.append(stick(s, [at(x, y, .05), at(x, y, .34 * k)], .035, "6b4a36")), out.append(ball(s, at(x, y, .46 * k), (.21 * k, .21 * k, .17 * k), ("f2a8c6", "f7c6d8", "8cc45c", "a9d46c")[int(n) % 4], detail=1, rough=.1, seed=int(n)))
        else:
            for j in range(2):
                cone(x, y, (.20 - .05 * j) * k, .42 * k, ("4f8f4a", "5fa350", "417d44")[(int(n) + j) % 3], .08 + .20 * j * k)
    from green import great_tree
    out += great_tree(s, .02 * 12, .02 * 12, .08, 4.3, .22, 11, crown=.86, count=34, blossom=("f2b0cc", "f9d0de"))
    return out


@scene("EndForest", "land")
def free_land(p, s):
    """The first picture of all, for the last time. Where he stood is the sun; where his castle was, the tree. Nobody holds it, and it is whole."""
    p.eye(s, (0, -28.0, 16.0), (0, 1.2, .55), 40)
    s.look = look(edge=.5, rim="fff2c0")
    s.sun(3.3, "fff2d4", -38, 42)
    s.air("c4d8f8", .9)
    from green import bird
    sea = sheet(s, "Sea", "5fb0d0", [(-90, -40, -.12), (90, -40, -.12), (90, 13, -.12), (-90, 13, -.12)])
    land = green_land(s)
    flock = [o for i in range(9) for o in bird(s, (4.6 + 1.15 * abs(i - 4) * (1.2 if i > 4 else 1), 3 + .5 * i, 7.6 + .55 * (i - 4) * (-1 if i > 4 else 1) * .6), .55, 200, "ffffff", up=(.9, .2, .6)[i % 3], wing="f4f0e8")]
    a = finish(s.shoot(p.w, p.h, only=[sea]), outer=0, inner=0, haze=("dcf0f4", .9, 30, 56))
    a = ink.over(sky(p, "fff0c8", "6fa8ee", "ffffff", .85, .46, 11), a)
    a = ink.over(a, finish(s.shoot(p.w, p.h, only=land), outer=1.2 * p.fine, inner=.6 * p.fine))
    p.painting(ink.grade(a, sat=1.12, contrast=1.04, expose=1.03), come=(0, 0, 1.03))
    sun = V((0, 14.5, 6.6))
    p.painting(ink.rays(p.w, p.h, "fff2c0", p.on(sun), range(0, 360, 15), .030, .80, .40, 5), add=True, come=(0, 0, 1.), alpha=(.3, 1))
    p.glow("fff6d8", (sun, .10, .95), (sun, .30, .40), alpha=(.6, 1))
    s.land = [sea]
    p.people(flock, come=(-.05, -.03, 1.0), outer=1.1)
    s.land = []
    p.drift("petal", 30, "ffd6e4", .007, 4)


def relic(s, i, x, y, z, lean, vine=True):
    """What is left of one of you: the sword in the earth, the mask on it, and at its hilt a strip of the cloak. -> everything, the cloth"""
    from faces import mask as own_mask
    k = 1.22
    way = V((lean, .04, -1)).normalized()
    hilt = V((x, y, z)) - way * .98 * k                      # so deep that the blade holds
    w = turned(s.cast("Sword"), hilt, way, front=(.1, 1, 0), size=k)
    q = 1 if lean > 0 else -1
    out = [w, *own_mask(s, hilt + way * .33 + V((.02 * q, .12, 0)), (-6, 8 * q, 13 * q), 1.02, cracked=True)]
    if vine:
        at = lambda h, r, a: V((x, y, z)) - way * h + V((np.cos(a) * r, np.sin(a) * r * .9, 0))
        out.append(stick(s, [at(.07 * j, .085, j * 1.25) for j in range(12)], .014, "4d8a44", r1=.005))
        out += [ball(s, at(.07 * j + .02, .125, j * 1.25), (.050, .025, .038), ("6fae52", "8cc45c")[j % 2], 30 * j, 1) for j in range(1, 12)]
    # The strip of cloth, knotted at the hilt, blows to the right of the picture.
    r = np.random.default_rng(20 + i)
    top = hilt - way * .12 + V((0, .03, 0))
    strips = []
    for j, (long, wide, drop) in enumerate(((.80, .150, .16), (.60, .110, .34))):
        n = 12
        up = [top + V((-long * u, .03 * j + .05 * np.sin(u * 5), -drop * u ** 1.3 + .060 * np.sin(u * 8 + i * 1.3 + j) * (.3 + u))) for u in np.linspace(0, 1, n)]
        low = [v + V((0, .0, -wide * (.45 + .55 * min(1, 4 * u)) * (1 - .25 * u) * (1 + .12 * r.uniform(-1, 1)))) for v, u in zip(up, np.linspace(0, 1, n))]
        data = bpy.data.meshes.new("Cloth")
        data.from_pydata([*up, *low], [], [(k_, k_ + 1, n + k_ + 1, n + k_) for k_ in range(n - 1)])
        m = bpy.data.materials.new("Cloth")
        data.materials.append(toon(m, s.look, lin("fbf4ea")))
        strips.append(s.link(bpy.data.objects.new("Cloth", data)))
    strips.append(ball(s, top + V((0, .03, -.03)), (.065, .06, .065), "fbf4ea"))
    return out, strips


def dyed(p, cloth, dye, others=(), after=None, come=(0, 0, 1.), **how):
    """White things that take a player's colour."""
    s = p.s
    walls = [o for o in s.land if not o.hide_render and o.type == "MESH"]
    a = finish(s.shoot(p.w, p.h, only=cloth, holdout=[*walls, *others]), **p.finely({"outer": 1.7, "inner": .7, **how}))
    p.put(np.dstack([after(a[..., :3]) if after else a[..., :3], a[..., 3]]), come, dye=dye)
    return p


RESTS = lambda i, alone: (0., -.90) if alone else ((1.02, -.30), (-1.02, -.30), (2.30, -.75), (-2.30, -.75))[i]     # where they knelt


@scene("EndForest", "rest", "Capital")
def rest(p, s):
    """The frame of `laid`. The tree is old, and where they knelt stand their swords; where the crown lay sits a hare."""
    from green import bird, grass, great_tree, overgrown, tangled
    z = by_the_tree(p, s)
    x, y = GX, GY
    s.without("OC_IslePlants", "OC_KeelRoots", "OC_Root", "OC_Coil", "OC_Finger", "OC_Wrist", "OC_Hawser", "OC_Rope", "OC_Strand", "OC_Shard", "OC_Sky", "OC_Cloud", "OC_Glow", "OC_Gold")
    overgrown(s, "Capital", 1.)
    s.haze = ("eaf4d0", .85, 10, 60)
    s.look = look(edge=.7, rim="fff2c0")
    lit(s, "Capital", 56, 36, 1.12)
    s.air("cfe0f4", .95)
    big = great_tree(s, TREE.x + .1, TREE.y - 1.6, z, 13.5, 1.05, 21, crown=1.05, low=.30, count=40, blossom=("f0a8c4", "f7c6d8"))
    for o in big[17:20]:                                    # its roots towards us would come out through the old arch
        o.hide_render = True
    big = big[:17] + big[20:]
    wood = [o for i, (a, b, t) in enumerate(((-8.5, -9, 7.5), (8.6, -10, 8.0), (-12.5, -14, 8.8), (12.8, -15, 9.4), (-6.2, -16, 7.4), (6.0, -17, 8.2))) for o in tree(s, x + a, y + b, t, 30 + i, SPRING_[i % 3], z=z)]
    h, aside = hare(s, x + .06, y + .45, 1.30, 78), hare(s, x + .92, y + .25, 1.30, 118)      # by whoever was alone it sits a little to the side
    near = [*flowers(s, x, y + 1.7, 3.6, .55, 46, 2, z=z), *grass(s, x, y + 1.4, 4.4, .9, 80, 3, z=z)]
    far = [*flowers(s, x, y - 1.6, 5.2, .9, 60, 6, z=z), *grass(s, x, y - .7, 4.6, 1.3, 90, 5, z=z)]
    flying = [o for i, (a, r) in enumerate((((x - 2.9, y - 2, z + 2.55), .26), ((x - 3.5, y - 2.4, z + 2.9), .22), ((x + 3.3, y - 2, z + 2.7), .24))) for o in bird(s, a, r, 200 - 60 * i, up=(.8, .3, .6)[i])]
    tone = lambda a: ink.grade(a, sat=1.12, contrast=1.05, expose=1.04, tint="fff8e0")
    all_ = [(needs, lacks, i, relic(s, i, x + RESTS(i, lacks == 2)[0], y + RESTS(i, lacks == 2)[1], z, (.10, -.12, -.08, .11)[i])) for needs, lacks, i in PARTY]
    away = absent([o for *_, (a, b) in all_ for o in (*a, *b)])
    p.back([*big, *wood, *h, *aside, *near, *far, *flying], tone, come=(0, 0, 1.05), sky=sky(p, "fbf4d0", "8cc0ee", "ffffff", .8, .7, 3))
    p.people(wood, tone, come=(0, 0, 1.05), outer=1.2)
    p.people(big, tone, come=(0, 0, 1.045), outer=1.5)
    p.glow("fff0b0", ((.26, .22), .42, .34), alpha=(.5, 1))
    p.people(far, tone, come=(0, 0, 1.04), outer=.9)
    away()
    for needs, lacks, i, (things, cloth) in sorted(all_, key=lambda q: -bool(q[0] in (4, 8))):
        there = absent([o for *_, (a, b) in all_ for o in (*a, *b) if o not in things and o not in cloth])
        p.who(needs, lacks).people(things, tone, come=(0, 0, 1.04))
        dyed(p, cloth, i + 1, things, tone, come=(0, 0, 1.04))
        there()
    for them, who in ((h, (2, 0)), (aside, (1, 2))):
        p.who(*who).people(them, tone, come=(0, 0, 1.04))
    p.who()
    p.people(flying, tone, come=(.06, -.03, 1.0), outer=1.2)
    p.people(near, tone, come=(0, 0, 1.04), outer=.9)
    p.drift("petal", 40, "ffc8da", .008, 7, come=(.12, -.03, 1.1))
    p.drift("mote", 40, "fff6c0", .004, 9, add=True)
