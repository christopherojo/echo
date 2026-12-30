"""
Nobody decided. They argue in the hall until they are stone, and the tangle closes over them; and when the land is green again, people come and
build their town round them. One frame for all of it: the throne to the left, the young tree to the right, the crown in the middle, and before it
those who quarrel about it. Also the still pictures for the title screen: `python title.py`.
"""
import numpy as np

import inkkit as ink
from drawing import finish
from endings import black, crowned, dyed, free_land, kite, LILAC, one_of, PARTY, SPRING_
from folk import child, face_of
from green import bird, deer, grass, great_tree, overgrown
from inkkit import F
from last import hare
from plants import ball, flowers, tree
from scenes import absent, crown, GOLD, guard, lit, look, scene, sheet, sky, slung, stick, thorns, turned, V
from stagekit import _mix, _node, _step, bpy, CLAUDE, land_paint, lin, Matrix, toon

HX, HY = 0., -216.2                                         # where they stand
TANGLE = ("OC_KeelRoots", "OC_Root", "OC_Coil", "OC_Finger", "OC_Wrist", "OC_Hawser", "OC_Rope", "OC_Strand", "OC_Shard", "OC_IsleRoots")


def repaint(s, which, colour, wide, near=-209, far=-224, high=3.):
    """Gives the floor's paint of one kind another colour. which(tint) -> the corners it means."""
    bpy.context.view_layer.update()                         # only now everything stands where it belongs
    for o in s.land:
        shade = o.data.color_attributes.get("Shade") if o.type == "MESH" else None
        if shade is None or shade.domain != "CORNER":
            continue
        n = len(shade.data)
        tint, of, at = np.empty(n * 4, "f4"), np.empty(n, "i4"), np.empty(len(o.data.vertices) * 3, "f4")
        shade.data.foreach_get("color", tint), o.data.loops.foreach_get("vertex_index", of), o.data.vertices.foreach_get("co", at)
        tint, m = tint.reshape(-1, 4), np.array(o.matrix_world)
        at = (at.reshape(-1, 3) @ m[:3, :3].T + m[:3, 3])[of]
        these = which(tint) & (abs(at[:, 0]) < wide) & (at[:, 1] < near) & (at[:, 1] > far) & (at[:, 2] < high)
        if these.any():
            tint[these] = (*colour, 1)
            shade.data.foreach_set("color", tint.ravel())
            o.data.update_tag()                             # else the picture still has the old paint
            o.data.update()
    bpy.context.view_layer.update()


def plain_floor(s):
    """The gold inlaid in the floor runs up between the two: in the picture it would lie in their hands. For this frame it is stone."""
    if not s.__dict__.get("plain"):
        s.plain = True
        repaint(s, lambda t: (t[:, 0] > .12) & (t[:, 0] > 1.7 * t[:, 2]), (.27, .245, .34), 3.6)


def mended(s):
    """The people have filled the black gaps between the slabs: a square, no ruin."""
    if not s.__dict__.get("mended"):
        s.mended = True
        repaint(s, lambda t: t[:, 0] < .13, (.40, .37, .42), 9., -207, -227)


def in_the_hall(p, s):
    plain_floor(s)
    p.eye(s, (0, -210.7, 3.05), (0, -228, 2.35), 66)


# ---- they ------------------------------------------------------------------------------------------------------------------
STONE, MOSS = "a9a4a6", "7fae4e"


def stony(s, moss=.3, stone=STONE, dark="8d8890"):
    """Weathered stone, with moss where rain stays on it."""
    m = bpy.data.materials.new("Statue")
    toon(m, s.look, lin(stone))
    nt = m.node_tree
    flat = next(n for n in nt.nodes if n.type == "RGB")
    ends = [l.to_socket for l in flat.outputs[0].links]
    seen, up = _node(nt, "NewGeometry"), _node(nt, "SeparateXYZ")
    nt.links.new(seen.outputs["Normal"], up.inputs[0])
    rough, fine = _node(nt, "TexNoise"), _node(nt, "TexNoise")
    rough.inputs["Scale"].default_value, fine.inputs["Scale"].default_value = 3.4, 1.7
    for n in (rough, fine):
        nt.links.new(seen.outputs["Position"], n.inputs["Vector"])
    colour = _mix(nt, lin(stone), lin(dark), _step(nt, fine.outputs[0], .45, .62))
    if moss:
        k = _node(nt, "Math", operation="MULTIPLY")
        nt.links.new(_step(nt, up.outputs[2], .55 - .75 * moss, .75 - .6 * moss), k.inputs[0])
        nt.links.new(_step(nt, rough.outputs[0], .66 - .34 * moss, .74 - .34 * moss), k.inputs[1])
        colour = _mix(nt, colour, _mix(nt, lin(MOSS), lin("5f8f42"), _step(nt, fine.outputs[0], .40, .60)), k.outputs[0])
    for e in ends:
        nt.links.new(colour, e)
    return m


def petrified(s, f, high=9., moss=.3):
    """Stone as far as that height of his body at rest, arms out: .5 to the knees, 1.42 to the neck, 9 all of him. The mask is paler, its slits are dark."""
    m, face, dark = stony(s, moss), stony(s, moss * .35, "cfc8c4", "b3acae"), bpy.data.materials.new("Slits")
    toon(dark, s.look, lin("2c2530"))
    for o in f.meshes:
        if o.hide_render:
            continue
        names = [q.name if q else "" for q in o.data.materials]
        for q in (m, face, dark):
            o.data.materials.append(q)
        n = len(names)
        rest = f.rig.matrix_world.inverted() @ o.matrix_world
        at = [rest @ v.co for v in o.data.vertices]
        for g in o.data.polygons:
            spots = [at[i] for i in g.vertices]
            if g.material_index >= n or max(v.z for v in spots) >= high:
                continue
            was, mid = names[g.material_index], sum(spots, V((0, 0, 0))) / len(spots)
            g.material_index = n + (2 if "echo" in was else 1 if "painted" in was and mid.z > 1.42 and abs(mid.x) < .13 else 0)
    if high > 2:
        f.dye = 0
    return f


def pointing(f, side, at, own=False, arm=.52):
    """The arm goes out and a finger points at a place."""
    goal = f.root.matrix_world @ V(at) if own else V(at)
    q = 1 if side == "_r" else -1
    a = f.spot("upperarm" + side)
    way = (goal - a).normalized()
    f.reach(side, a + way * arm * f.root.matrix_world.to_scale().x, (.4 * q, -.3, -1))
    f.palm(side, way, (0, 0, -1), own=False).fingers(side, .95)
    from mathutils import Matrix as M
    for k in (2, 3):                                        # the first finger stays straight
        n = f"index_0{k}{side}"
        if f.has(n):
            f.rig.pose.bones[n].matrix_basis = M()
    bpy.context.view_layer.update()
    return f


SPOTS = ((.62, 0.), (-.62, 0.), (2.05, -.35), (-2.05, -.35))
THRONE, YOUNG = V((12.5, -219.5, 8.0)), V((-12.5, -219.5, 8.0))  # where they are in the picture: an arm straight at them would be lost behind him


def quarrel(s, i, how, spot=None, ghost=False, z=None, size=1.):
    """One of the four in the pose of that season. The first and the second stand nose to nose; those outside point across them."""
    x, y = spot or (HX + SPOTS[i][0], HY + SPOTS[i][1])
    z = s.ground(x, y) if z is None else z
    q = 1 if i % 2 == 0 else -1                             # the first stands to the left in the picture, and looks to the right
    f = guard(s, True, sword=False, ghost=LILAC) if ghost else one_of(s, i, sword=False)
    f.clip("Guard_Idle", share=(.2, .7, .45, .9)[i])
    f.at(x, y, z, size=size)
    near, far = ("_r", "_l") if q > 0 else ("_l", "_r")     # the arm towards us, and the other
    ahead = lambda a, b, c: f.root.matrix_world @ V((b * (1 if near == "_r" else -1), a, c))      # before him, towards us, up
    if how == "winter" and i < 2:                           # not another word: back to back, arms crossed
        f.look((x + 6 * q, y + 2.6, z), 0).bow(3).nod(-4, -8 * q)
        for side, k in ((near, 1), (far, -1)):
            w = 1 if side == "_r" else -1
            f.reach(side, f.root.matrix_world @ V((-.13 * w, .24, 1.20 + .05 * k)), (.9 * w, .1, -.5)).palm(side, (-1 * w, .1, .12), (0, -1, 0)).fingers(side, .4)
        return [f]
    if i > 1:
        f.look((x - 6 * q, y + 3.4, z), 0).bow(9).nod(-4, -8 * q)
        pointing(f, near, f.root.matrix_world @ V((-.30 * (1 if near == "_r" else -1), 1.2, 1.36 + .06 * (i == 3))))
        w = 1 if far == "_r" else -1
        f.reach(far, f.root.matrix_world @ V((.30 * w, .02, 1.0)), (.9 * w, -.4, .1)).fingers(far, .7)
        if how == "winter":
            for side in (near, far):
                w = 1 if side == "_r" else -1
                f.reach(side, f.root.matrix_world @ V((.32 * w, .04, .98)), (.9 * w, -.5, .1)).fingers(side, .6)
        return [f]
    f.look((x - 6 * q, y + 2.9, z), 0)
    if how == "summer":
        f.bow(5).nod(0)
        pointing(f, far, THRONE if q > 0 else YOUNG)
        pointing(f, near, ahead(.9, -.10, 1.34), arm=.42)
    elif how == "autumn":                                   # now each of them wants what the other wanted; and both shout
        f.bow(12).nod(-8)
        pointing(f, far, YOUNG + V((0, 0, 1)) if q > 0 else THRONE)
        w = 1 if near == "_r" else -1
        f.reach(near, f.root.matrix_world @ V((.46 * w, .20, 1.62)), (.9 * w, -.1, -.8)).palm(near, (.2 * w, .1, 1), (0, 1, 0)).fingers(near, .25)
    else:                                                   # spring, and for ever: nose to nose
        f.bow(13).nod(-9)
        pointing(f, far, THRONE if q > 0 else YOUNG)
        pointing(f, near, ahead(.9, -.10, 1.28), arm=.38)
    return [f]


def snow_on(s, f, much=1.):
    out = []
    for bone, up, r in (("Head", .245, .135), ("upperarm_r", .085, .085), ("upperarm_l", .085, .085), ("lowerarm_r", .07, .05), ("lowerarm_l", .07, .05)):
        at = f.spot(bone) + V((0, 0, up))
        out.append(ball(s, at, (r, r, r * .62 * much), "f8faff", rough=.07, seed=len(out), detail=3))
    return out


def snail(s, at, size=.05, turn=0.):
    before = len(s.mine)
    stick(s, [V((-1.3, 0, .08)), V((-.4, 0, .14)), V((.7, 0, .16)), V((1.15, 0, .42)), V((1.25, 0, .72))], .26, "e2c49a", r1=.20)
    for r, a in ((.78, 0), (.52, .2), (.28, .35)):
        ball(s, (-.15, -.10 - .20 * a, .86), (r, r * .62, r), ("b8703c", "d8955a", "f0c080")[int(a * 6 + .5) if a else 0], 10, 3)
    for q in (-1, 1):
        stick(s, [V((1.25, .08 * q, .8)), V((1.42, .20 * q, 1.22))], .045, "e2c49a"), ball(s, (1.43, .20 * q, 1.26), .09, "2a1820", detail=1)
    made = s.mine[before:]
    m = Matrix.Translation(V(at)) @ Matrix.Rotation(np.radians(turn), 4, "Z") @ Matrix.Scale(size, 4)
    for o in made:
        o.matrix_world = m @ o.matrix_world
    bpy.context.view_layer.update()
    return made


def cobweb(s, a, b, down=.16, r=.0011):
    """Between two points, and a little below them: threads from one to the other, and rounds across them."""
    a, b = V(a), V(b)
    mid = (a + b) / 2 - V((0, 0, down * .42))
    ends = [a, b, a - V((0, 0, down)), b - V((0, 0, down * .8)), (a + b) / 2 + V((0, 0, .012)), (a + b) / 2 - V((0, 0, down * 1.05)), a - V((0, 0, down * .5)), b - V((0, 0, down * .42))]
    ends.sort(key=lambda v: np.arctan2((v - mid).z, (v - mid).x))
    out = [stick(s, [mid, e], r, "f4f2ff", glow=.9) for e in ends]
    for t in (.24, .42, .60, .78, .95):
        line = []
        for e, g in zip(ends, ends[1:] + ends[:1]):
            line += [mid.lerp(e, t), mid.lerp((e + g) / 2, t * .88)]
        out.append(stick(s, [*line, line[0]], r * .8, "f4f2ff", glow=.9))
    for k, (e, t) in enumerate(zip(ends, (.6, .42, .95, .78, .24, .6, .95, .42))):
        out.append(ball(s, mid.lerp(e, t), .0032, "ffffff", glow=1.2, detail=1))
    return out


def pairs(p, s, how, make=None, after=None, among=(), come=(0, 0, 1.03), first=None, ghost=None, echo=True):
    """
    All who quarrel, as layers for one to four; the partner of somebody alone is his own echo. make(f, i, ghost) -> what else he has on him.
    ghost: how much of the echo is to be seen at the start and at the end.
    """
    from endings import party
    seats = [(1, 0, 0, False), (2, 0, 1, False), (1, 2, 1, True), (4, 0, 2, False), (8, 0, 3, False)]
    made = []
    for needs, lacks, i, alone in seats:
        if alone and not echo:
            continue
        fs = quarrel(s, i, how, ghost=alone)
        more = make(fs[0], i, alone) if make else []
        made.append((needs, lacks, i, alone, fs, more))
    everything = [o for *_, fs, more in made for o in (*fs, *more)]
    if first:
        there = absent(everything)
        first()
        there()
    for needs, lacks, i, alone, fs, more in made:
        if not alone:
            there = absent([o for o in everything if o not in fs and o not in more])
            p.who(needs, lacks).shade([*fs, *more], list(among))
            there()
    for needs, lacks, i, alone, fs, more in sorted(made, key=lambda q: -bool(q[0] in (4, 8))):
        there = absent([o for o in everything if o not in fs and o not in more])
        p.who(needs, lacks).people([*fs, *more], (lambda a: ink.grade(a, expose=1.05, tint="e0c8ff")) if alone else after, come=come, alpha=(ghost or (.88, .88)) if alone else (1, 1), outer=1.9)
        there()
    p.who()
    return {(i, alone): (fs[0], more) for needs, lacks, i, alone, fs, more in made}


SEASONS = dict(summer=dict(side=40, high=44, strong=1.05, air=("cfd4ff", .85), tint="fff6e4", expose=1.04, sat=1.05), autumn=dict(side=-64, high=24, strong=1.35, air=("d8b8d0", 1.05), tint="ffdcae", expose=1.10, sat=1.12),
               winter=dict(side=-40, high=34, strong=.60, air=("8fa2ec", .95), tint="ccd8ff", expose=.95, sat=.85), spring=dict(side=58, high=30, strong=1.05, air=("c4e0d8", .9), tint="f2ffdc", expose=1.02, sat=1.08))


def season_(p, s, how, cover=None):
    in_the_hall(p, s)
    t = SEASONS[how]
    overgrown(s, "Capital", None) if cover is None else overgrown(s, "Capital", cover[0], **{"grey": cover[1], **(cover[2] if len(cover) > 2 else {})})
    s.look = look(edge=.6, rim="fff2d8" if how != "winter" else "c4d4ff")
    lit(s, "Capital", t["side"], t["high"], t["strong"])
    s.air(*t["air"])
    return lambda a: ink.grade(a, expose=t["expose"], tint=t["tint"], sat=t["sat"], contrast=1.05)


@scene("EndStone", "summer", "Capital")
def summer(p, s):
    """One points to the throne, one to the tree. Between them, where neither looks, is the crown."""
    tone = season_(p, s, "summer")
    pairs(p, s, "summer", after=tone, first=lambda: p.back((), tone, come=(0, 0, 1.03), far=15))
    p.glow(GOLD, ((0, -227.5, 3.9), .10, .55))


@scene("EndStone", "autumn", "Capital")
def autumn(p, s):
    tone = season_(p, s, "autumn")
    pairs(p, s, "autumn", after=tone, first=lambda: p.back((), tone, come=(0, 0, 1.03), far=15))
    p.glow(GOLD, ((0, -227.5, 3.9), .08, .35))
    p.drift("petal", 60, "e07a34", .013, 5, come=(.10, .04, 1.05), colours=("e07a34", "f0a040", "b8502c"))


@scene("EndStone", "winter", "Capital")
def winter(p, s):
    tone = season_(p, s, "winter", (1.35, .30, dict(moss=("e2e9fb", "ffffff"), leaf=("5a6284", "f4f7ff"))))
    pairs(p, s, "winter", make=lambda f, i, ghost: snow_on(s, f), after=tone, first=lambda: p.back((), tone, come=(0, 0, 1.03), far=15))
    p.glow(GOLD, ((0, -227.5, 3.9), .07, .30))
    p.drift("mote", 150, "ffffff", .008, 5, come=(.04, .10, 1.10))


def mossy(s, f, high, moss):
    petrified(s, f, high, moss)
    q = np.random.default_rng(int(abs(f.root.matrix_world.translation.x) * 100))
    out = []
    for bone, spread, n in (("foot_r", .12, 4), ("foot_l", .12, 4), ("calf_r", .09, 3), ("calf_l", .09, 3)):
        at = f.spot(bone)
        out += [ball(s, at + V((q.uniform(-1, 1) * spread, q.uniform(-1, 1) * spread, q.uniform(-.10, .10))), q.uniform(.035, .07), ("6f9f46", "86b854", "5f8f42")[k % 3], detail=1, rough=.16, seed=k) for k in range(n)]
    return out


@scene("EndStone", "spring", "Capital")
def spring(p, s):
    """Moss up the legs, a bird on the finger that points. And behind them the roots come up, and nobody sees it."""
    tone = season_(p, s, "spring", (.45, .15))
    roots = []
    for i, (w, r) in enumerate((([(-9, -224, 0), (-7.4, -223, 4.6), (-4.8, -222.4, 6.2), (-2.7, -222, 4.9)], .34), ([(9.5, -224, 0), (7.6, -223, 5.2), (5.0, -222.4, 6.6), (3.0, -222, 5.1)], .36), ([(-4.2, -226, 0), (-3.4, -225, 5.4), (-1.6, -224.6, 7.4), (.2, -224.4, 7.0)], .34), ([(5.0, -227, 0), (4.0, -226, 6.4), (2.0, -225.6, 8.2), (.2, -225.4, 8.1)], .34))):
        roots += thorns(s, w, r, 40 + i)

    def make(f, i, ghost):
        more = mossy(s, f, .62, .75)
        if i == 0:
            more += bird(s, f.spot("hand_l") + V((.10, 0, .16)), .17, 150, "f2c24c", False, "d8963a")
        return more
    pairs(p, s, "spring", make=make, after=tone, among=roots, first=lambda: (p.back(roots, tone, come=(0, 0, 1.03), far=15), p.people(roots, lambda a: ink.grade(a, expose=.95), come=(0, -.05, 1.05), when=(.25, .75))))
    p.glow(GOLD, ((0, -227.5, 3.9), .07, .20))
    p.drift("petal", 26, "ffd0e0", .011, 6)


def nose_to_nose(p, s, how, wide=36.):
    plain_floor(s)
    z = s.ground(HX, HY)
    p.eye(s, (HX, HY + 2.9, z + 1.52), (HX, HY, z + 1.60), wide)
    t = SEASONS["spring"]
    overgrown(s, "Capital", .5, grey=.3)
    s.look = look(edge=.9, rim="fff2d8")
    lit(s, "Capital", 52, 34, 1.0)
    s.air(*t["air"])
    return z


@scene("EndStone", "web", "Capital")
def web(p, s):
    """Close: nose to nose, and between the two noses a cobweb. A snail has got as far as a mask."""
    nose_to_nose(p, s, "spring")
    tone = lambda a: ink.grade(a, tint="fbfff2", contrast=1.06, expose=1.0)
    snails = {}

    def make(f, i, ghost):
        out = mossy(s, f, 1.30, .8)
        if i == 0:
            m = f.matrix("Head") @ f.rig.data.bones["Head"].matrix_local.inverted()
            snails["at"] = m @ V((.10, .10, 1.70))
            out += snail(s, snails["at"], .034, 150)
        return out
    got = pairs(p, s, "spring", make=make, after=tone, first=lambda: p.back((), tone, come=(0, 0, 1.05), far=20))
    a, b = (f.matrix("Head") @ f.rig.data.bones["Head"].matrix_local.inverted() @ V((0, .175, 1.52)) for f in (got[0, False][0], got[1, False][0]))
    web_ = cobweb(s, a + V((0, .03, .02)), b + V((0, .03, .02)), .20)
    p.people(web_, come=(0, 0, 1.03), outer=0, inner=0, land=False)


def slits_back(s):
    """The masks as they are."""
    for o, data in s.__dict__.pop("masks", []):
        o.data = data


def no_slits(s, f):
    """Other eyes are drawn instead. The slits lie on the mask like two leaves: they are pushed into the head."""
    for o in f.meshes:
        slits = {i for i, m in enumerate(o.data.materials) if m and "echo" in m.name}
        if not slits or f.rig.name in o.data.name:
            continue
        s.masks = [(o, o.data)]
        o.data = o.data.copy()
        for g in o.data.polygons:
            if g.material_index in slits and g.center.z > 1.45 and abs(g.center.x) < .1:
                for k in g.vertices:
                    o.data.vertices[k].co = (0, .05, 1.52)
        for i in slits:
            o.data.materials[i] = o.data.materials[i].copy()
            o.data.materials[i]["lit"] = 0.


def on_mask(x):
    """How far forward the mask lies there, at the height of its eyes."""
    return .206 - .26 * abs(x) - 3. * x * x


def happy(s, f):
    """The slits of a mask, shut and bent to a laugh; and tears of it."""
    no_slits(s, f)
    before = len(s.mine)
    for k in (-1, 1):
        line = [(k * .053 + x, 1.517 + .031 * (1 - (x / .036) ** 2)) for x in np.linspace(-.036, .036, 9)]
        stick(s, [V((a, on_mask(a), b)) for a, b in line], .0115, "1a1018", r1=.0115)
        for j, (dx, dy, dz, r) in enumerate(((.085, .02, .035, .021), (.135, .05, .085, .027))):
            ball(s, (k * (.052 + dx), .150 + dy, 1.536 + dz), (r, r, r * 1.45), "aee0ff", 40 * k, detail=2, glow=.7)
    made = s.mine[before:]
    m = f.matrix("Head") @ f.rig.data.bones["Head"].matrix_local.inverted()
    for o in made:
        o.matrix_world = m @ o.matrix_world
    bpy.context.view_layer.update()
    return made


def shakes(s, f, colour="fffbe8"):
    """Short strokes round a head that shakes with laughter."""
    at, r = f.spot("Head") + V((0, 0, .10)), .31
    way = V(s.cam.matrix_world.translation) - at
    up, side = V((0, 0, 1)), way.cross(V((0, 0, 1))).normalized()
    out = []
    for k, w in enumerate(np.radians((58, 78, 98, 118))):
        d = side * np.cos(w) + up * np.sin(w)
        out.append(stick(s, [at + d * r, at + d * (r + (.075, .11, .085, .10)[k])], .009, colour, glow=1., r1=.005))
    return out


@scene("EndStone", "agree", "Capital")
def agree(p, s):
    """And then they laugh. Heads thrown back, tears in their eyes; moss flies, and the bird. Below the neck nothing moves."""
    z = nose_to_nose(p, s, "spring", 42)
    tone = lambda a: ink.grade(a, tint="fff0cc", contrast=1.04, expose=1.06, sat=1.08)

    def make(f, i, ghost):
        f.nod(-26, (-16, 16, -12, 12)[i], (-8, 8, -6, 6)[i])
        out = [] if ghost else mossy(s, f, 1.36, .7)
        return [*out, *happy(s, f), *shakes(s, f)]
    pairs(p, s, "spring", make=make, after=tone, first=lambda: p.back((), tone, come=(0, 0, 1.05), far=20))
    p.glow("ffd870", ((HX, HY, z + 1.7), .30, .35), alpha=(.2, 1))
    p.people(bird(s, (HX + .02, HY + .1, z + 2.05), .13, 40, "f2c24c", True, "d8963a", .9), come=(0, -.12, .9), land=False)
    p.drift("petal", 34, "9fc85c", .012, 8, come=(0, -.10, .9))


def closing(s):
    """Behind them, from both sides and over throne, tree and crown: it bends down like fingers."""
    q, out = np.random.default_rng(6), []
    for i in range(17):
        side = 1 if i % 2 else -1
        x, y = side * (3.2 + 1.25 * (i // 2) + q.uniform(-.3, .3)), -221.5 - 1.1 * (i % 5) - q.uniform(0, 1)
        top, reach = q.uniform(5.2, 8.6), side * q.uniform(2.6, 5.0)
        out += thorns(s, [(x * 1.35, y, -.5), (x * 1.22, y + .2, top * .55), (x * 1.0, y + .5, top * .92), (x - reach * .45, y + .9, top), (x - reach * .85, y + 1.2, top * .86), (x - reach, y + 1.3, top * .62)], q.uniform(.26, .46), 900 + i, ("4a2a86", "5b2f9e", "3b2272")[i % 3])
    return out


def startled(s, f, colour="ffe2a0"):
    """The light in the slits, round with fright."""
    no_slits(s, f)
    before = len(s.mine)
    for k in (-1, 1):
        ball(s, (k * .053, on_mask(.053) - .012, 1.540), (.033, .020, .037), "1a1018", detail=3), ball(s, (k * .053, on_mask(.053) - .003, 1.540), (.024, .020, .027), colour, detail=3, glow=2.2)
    made = s.mine[before:]
    m = f.matrix("Head") @ f.rig.data.bones["Head"].matrix_local.inverted()
    for o in made:
        o.matrix_world = m @ o.matrix_world
    bpy.context.view_layer.update()
    return made


@scene("EndStone", "cant", "Capital")
def cant(p, s):
    """They want to turn to the crown, and can't: stone to the neck, in the middle of their quarrel. Only their heads still move; they see it. And behind them it bends over the crown."""
    in_the_hall(p, s)
    overgrown(s, "Capital", .6, grey=.3)
    s.look = look(edge=.8, rim="d4b0ff")
    lit(s, "Capital", 60, 34, 1.0)
    s.air("a894e0", .95)
    tone = lambda a: ink.grade(a, expose=.95, tint="e2d0ff", contrast=1.10)
    roots = closing(s)

    def make(f, i, ghost):
        q = 1 if i % 2 == 0 else -1
        # The inner two look at each other's faces and then at us; the outer two down at themselves.
        f.nod(*((16, -40 * q, 4 * q) if i < 2 else (32, -30 * q, 0)))
        eyes = startled(s, f)
        return [*(mossy(s, f, 1.40, .40) if not ghost else []), *eyes]
    pairs(p, s, "spring", make=make, after=tone, among=roots, first=lambda: (p.back(roots, tone, come=(0, 0, 1.03), far=15), p.people(roots, lambda a: ink.grade(a, expose=.85), come=(0, -.10, 1.06), when=(.10, .50))), ghost=(.9, 0))
    p.glow(GOLD, ((0, -227.5, 3.9), .06, .6), alpha=(1, .4))
    p.drift("splinter", 30, "dcc0ff", .010, 6)


@scene("EndStone", "closes", "Capital")
def closes(p, s):
    """The first of them, close. The stone goes over the mask, the light in its eyes goes out, and roots lay themselves over it all."""
    plain_floor(s)
    overgrown(s, "Capital", .6, grey=.3)
    s.look = look(edge=.9, rim="d4b0ff")
    f = quarrel(s, 0, "spring")[0]
    h = f.spot("Head") + V((0, 0, .10))
    f.nod(10, -40)
    p.eye(s, h + V((-.42, 1.55, .06)), h + V((-.06, 0, -.02)), 38)
    lit(s, "Capital", 60, 26, .6)
    s.air("8a78cc", .75)
    tone = lambda a: ink.grade(a, expose=.78, tint="d0b8ff", contrast=1.14)
    p.back([f], tone, come=(0, 0, 1.05), far=12)
    mossy(s, f, 1.40, .4)
    eyes = startled(s, f)
    p.people([f, *eyes], tone, come=(0, 0, 1.03), outer=2.)
    for o in eyes:
        o.hide_render = True
    p.glow("ffffff", (h + V((-.02, .14, .0)), .10, .30), alpha=(1, 0), dye=1)
    slits_back(s)                                           # dark now, as in every statue
    petrified(s, f, 9., .35)
    p.people([f], tone, come=(0, 0, 1.03), outer=2., when=(.15, .55))
    x, y, zz = h
    q, roots = np.random.default_rng(12), []
    for i in range(13):
        side, base = (1 if i % 2 else -1), q.uniform(-.75, .55)
        roots += thorns(s, [(x + side * 1.7, y + .1, zz + base * 1.4 - .1), (x + side * 1.0, y + .40, zz + base * 1.2 + q.uniform(-.05, .15)), (x + side * .42, y + .50, zz + base + q.uniform(-.05, .12)), (x - side * q.uniform(.0, .3), y + .50, zz + base * .9 + q.uniform(-.10, .06)), (x - side * q.uniform(.45, .9), y + .32, zz + base * .8 - q.uniform(.05, .25))], q.uniform(.055, .095), 60 + i, ("3b2272", "4a2a86", "2d1a58")[i % 3])
    p.people(roots[:len(roots) // 2], lambda a: ink.grade(a, expose=.7), come=(0, -.04, 1.05), when=(.45, .75), land=False, outer=2.2)
    p.people(roots, lambda a: ink.grade(a, expose=.6), come=(0, -.04, 1.05), when=(.68, .95), land=False, outer=2.2)


scene("EndStone", "black")(black)


# ---- the town ---------------------------------------------------------------------------------------------------------------
scene("EndTown", "land")(free_land)                         # the same green land as after the burying


def pieces(s, file, names, at, turn=0., size=1., hide=()):
    """Things out of another land's file, as they are there, their feet at a place."""
    known = s.__dict__.setdefault("loans", {})
    missing = [n for n in names if (file, n) not in known]
    if missing:
        with bpy.data.libraries.load(str(CLAUDE / file)) as (_, here):
            here.objects = missing
        for n, o in zip(missing, here.objects):
            o.data.use_fake_user = o.use_fake_user = True
            for m in o.data.materials:
                if m:
                    land_paint(m)
            known[file, n] = o
    made = []
    m = Matrix.Translation(V(at)) @ Matrix.Rotation(np.radians(turn), 4, "Z") @ Matrix.Scale(size, 4)
    first = known[file, names[0]]
    for n in names:
        o = s.link(known[file, n].copy())
        o.hide_render = False
        r = first.matrix_world.to_3x3().to_4x4()
        o.matrix_world = m @ Matrix.Translation(known[file, n].location - first.location) @ r
        made.append(o)
    bpy.context.view_layer.update()
    return made


def tent(s, at, size=1., turn=0., colour="e8d3a4", stripe="d8674a"):
    before = len(s.mine)
    n = 9
    top, foot = V((0, 0, 2.5)), [V((np.cos(a) * 1.75, np.sin(a) * 1.75, 0)) for a in np.linspace(0, 6.283, n * 2 + 1)[:-1]]
    waist = [V((v.x * .82, v.y * .82, 1.02)) for v in foot]
    for i in range(n * 2):
        if i in (4, 5):                                     # the way in
            continue
        j = (i + 1) % (n * 2)
        c = colour if i % 2 else stripe
        sheet(s, "Tent", c, [foot[i], foot[j], waist[j], waist[i]]), sheet(s, "Tent", c, [waist[i], waist[j], top])
    sheet(s, "In", "4a3238", [foot[4] * .96, foot[6] * .96, waist[6] * .96, waist[5] * 1.0, waist[4] * .96])
    for i in (4, 6):
        sheet(s, "Flap", colour, [foot[i], foot[i] * 1.0 + (foot[i] - foot[5]) * .55 + V((0, .3, 0)), waist[i]])
    stick(s, [V((0, 0, 2.4)), V((0, 0, 3.1))], .035, "6b4a36"), sheet(s, "Flag", stripe, [V((0, 0, 3.1)), V((-.62, 0, 2.95)), V((0, 0, 2.78))])
    return moved(s, before, at, turn, size)


def moved(s, before, at, turn=0., size=1.):
    made = s.mine[before:]
    m = Matrix.Translation(V(at)) @ Matrix.Rotation(np.radians(turn), 4, "Z") @ Matrix.Scale(size, 4)
    bpy.context.view_layer.update()
    for o in made:
        o.matrix_world = m @ o.matrix_world
    bpy.context.view_layer.update()
    return made


def box(s, name, colour, low, high, taper=0.):
    (x0, y0, z0), (x1, y1, z1) = low, high
    t = taper
    v = [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0), (x0 + t, y0 + t, z1), (x1 - t, y0 + t, z1), (x1 - t, y1 - t, z1), (x0 + t, y1 - t, z1)]
    data = bpy.data.meshes.new(name)
    data.from_pydata(v, [], [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)])
    m = bpy.data.materials.new(name)
    data.materials.append(toon(m, s.look, lin(colour)))
    return s.link(bpy.data.objects.new(name, data))


def house(s, at, turn=0., wide=4.2, deep=3.8, high=2.6, floors=1, wall="f4e6cc", roof="c8553c", beam="6b4636", seed=0, lit_=False):
    """A house of the town: whitewash and beams, a steep roof, shutters, flowers at the windows. Its door looks along +y."""
    before, q = len(s.mine), np.random.default_rng(seed)
    w, d, h = wide / 2, deep / 2, high * floors
    box(s, "Foot", "a89c94", (-w - .06, -d - .06, -.4), (w + .06, d + .06, .32))
    box(s, "Wall", wall, (-w, -d, .3), (w, d, h))
    top = h + wide * .62
    gable = lambda y: sheet(s, "Gable", wall, [(-w, y, h), (w, y, h), (0, y, top)])
    gable(d), gable(-d)
    for q_ in (-1, 1):                                      # the roof, in rows of tiles that lap over each other
        rows = 6
        for r in range(rows):
            a, b = r / rows, (r + 1) / rows + .03
            x0, x1 = q_ * (w + .42) * (1 - a), q_ * (w + .42) * (1 - b)
            z0, z1 = h - .26 + (top + .26 - h + .10) * a, h - .26 + (top + .26 - h + .10) * b
            light = 1 - .05 * (r % 2)
            c = "".join(f"{int(int(roof[k:k + 2], 16) * light):02x}" for k in (0, 2, 4))
            sheet(s, "Tiles", c, [(x0, -d - .35, z0 + .07), (x0, d + .35, z0 + .07), (x1, d + .35, z1), (x1, -d - .35, z1)])
            sheet(s, "Edge", "7c3428" if roof[0] == "c" else "4a4a5a", [(x0, d + .35, z0 - .02), (x0, d + .35, z0 + .07), (x1, d + .35, z1), (x1, d + .35, z1 - .09)])
    y = d + .015
    line = lambda a, b, t=.075: sheet(s, "Beam", beam, [(a[0] - (b[1] - a[1]) / np.hypot(b[0] - a[0], b[1] - a[1]) * t, y + .02, a[1] + (b[0] - a[0]) / np.hypot(b[0] - a[0], b[1] - a[1]) * t), (b[0] - (b[1] - a[1]) / np.hypot(b[0] - a[0], b[1] - a[1]) * t, y + .02, b[1] + (b[0] - a[0]) / np.hypot(b[0] - a[0], b[1] - a[1]) * t),
                                                               (b[0] + (b[1] - a[1]) / np.hypot(b[0] - a[0], b[1] - a[1]) * t, y + .02, b[1] - (b[0] - a[0]) / np.hypot(b[0] - a[0], b[1] - a[1]) * t), (a[0] + (b[1] - a[1]) / np.hypot(b[0] - a[0], b[1] - a[1]) * t, y + .02, a[1] - (b[0] - a[0]) / np.hypot(b[0] - a[0], b[1] - a[1]) * t)])
    for f in range(floors + 1):
        line((-w, .35 + f * high if f < floors else h), (w, .35 + f * high if f < floors else h))
    line((-w + .06, .3), (-w + .06, h)), line((w - .06, .3), (w - .06, h)), line((0, h), (0, top - .2)), line((-w * .55, h + .05), (0, h + wide * .30)), line((w * .55, h + .05), (0, h + wide * .30))
    glass, frame_ = "ffd98a" if lit_ else "8fb4cc", ("4f8f9a", "8a5a3a", "6f9f56", "b8703c")[seed % 4]

    def window(x, z, k=1.):
        sheet(s, "Glass", glass, [(x - .30 * k, y + .03, z - .38 * k), (x + .30 * k, y + .03, z - .38 * k), (x + .30 * k, y + .03, z + .38 * k), (x - .30 * k, y + .03, z + .38 * k)], glow=1.3 if lit_ else 0.)
        for e in (-1, 1):
            sheet(s, "Shutter", frame_, [(x + e * .34 * k, y + .05, z - .42 * k), (x + e * .60 * k, y + .05, z - .42 * k), (x + e * .60 * k, y + .05, z + .42 * k), (x + e * .34 * k, y + .05, z + .42 * k)])
        stick(s, [V((x, y + .05, z - .38 * k)), V((x, y + .05, z + .38 * k))], .022, beam), stick(s, [V((x - .3 * k, y + .05, z)), V((x + .3 * k, y + .05, z))], .022, beam)
        box(s, "Flowerbox", "8a5a3a", (x - .36 * k, y, z - .60 * k), (x + .36 * k, y + .20, z - .44 * k))
        for j in range(5):
            ball(s, (x + (-.30 + .15 * j) * k, y + .12, z - .36 * k), .085 * k, ("e8607a", "f7c6d8", "ffd86a", "6fae52")[(j + seed) % 4], detail=1)
    sheet(s, "Door", frame_, [(-w * .46 - .42, y + .03, .3), (-w * .46 + .42, y + .03, .3), (-w * .46 + .42, y + .03, 1.95), (-w * .46, y + .03, 2.22), (-w * .46 - .42, y + .03, 1.95)])
    ball(s, (-w * .46 + .28, y + .07, 1.15), .045, "e8b84a", detail=1), box(s, "Step", "b8aca4", (-w * .46 - .6, d, -.2), (-w * .46 + .6, d + .42, .16))
    window(w * .46, 1.42), window(0, h + wide * .17, .72)
    for f in range(1, floors):
        window(-w * .46, f * high + 1.42), window(w * .46, f * high + 1.42)
    box(s, "Chimney", "a87a68", (w * .42, -d * .3, h + .3), (w * .42 + .5, -d * .3 + .5, top + .45))
    return moved(s, before, at, turn)


def smoke(s, at, n=5, size=.3):
    return [ball(s, V(at) + V((-.13 * k + .06 * np.sin(k * 2), 0, .27 * k)), size * (.5 + .20 * k), "f4f0f4", detail=3, rough=.05, seed=k) for k in range(n)]


def stall(s, at, turn=0., cloth="e8c04a", goods=("d8453a", "f0a040", "8cc45c")):
    before = len(s.mine)
    box(s, "Table", "9a6a44", (-1.1, -.45, 0), (1.1, .45, .92))
    for x in (-1.05, 1.05):
        for y in (-.42, .5):
            stick(s, [V((x, y, 0)), V((x, y, 2.05 - .25 * (y > 0)))], .045, "6b4636")
    for k in range(7):
        x0, x1 = -1.25 + 2.5 * k / 7, -1.25 + 2.5 * (k + 1) / 7
        c = cloth if k % 2 else "fbf2e2"
        sheet(s, "Awning", c, [(x0, -.55, 2.22), (x1, -.55, 2.22), (x1, .78, 1.86), (x0, .78, 1.86)]), sheet(s, "Awning", c, [(x0, .78, 1.86), (x1, .78, 1.86), (x1, .80, 1.66), ((x0 + x1) / 2, .80, 1.58), (x0, .80, 1.66)])
    q = np.random.default_rng(int(abs(at[0]) * 10))
    for k in range(18):
        ball(s, (-.92 + .23 * (k % 9), .10 + .24 * (k // 9), 1.0), .10, goods[(k // 3) % len(goods)], detail=1)
    return moved(s, before, at, turn)


def folk_(s, name, clip, x, y, to=None, share=.5, size=1.):
    z = s.ground(x, y)
    f = s.cast(name).clip(clip, share=share).at(x, y, z, size=size)
    return f.look((*to, 0)) if to else f


def bunting(s, a, b, sag=.7, n=16, colours=("e8607a", "f6dc7c", "8cc4dc", "a9d46c", "f7f0e4")):
    a, b = V(a), V(b)
    at = lambda t: a.lerp(b, t) - V((0, 0, sag * 4 * t * (1 - t)))
    out = [stick(s, [at(t) for t in np.linspace(0, 1, 15)], .012, "f4ecd8")]
    for k in range(n):
        t0, t1 = (k + .15) / n, (k + .85) / n
        out.append(sheet(s, "Flag", colours[k % len(colours)], [at(t0), at(t1), at((t0 + t1) / 2) - V((0, 0, .34 * (b - a).length / n * 1.25))]))
    return out


def green_hall(p, s, cover=1., k=1.12, sky_=("fbf4d0", "8cc0ee", "ffffff"), big=True, haze=("eaf4d8", .7, 16, 90)):
    """The hall when the forest has had it for a long time; the tree has grown, and of the king's things only the throne stands yet."""
    s.without(*TANGLE, "OC_Sky", "OC_Cloud", "OC_Glow", "OC_IslePlants", "OC_Plants", "OC_CityPlants", "OC_KeelPlants", "OC_Crown", "OC_Ring")
    overgrown(s, "Capital", cover)
    s.haze = haze
    s.look = look(edge=.6, rim="fff2c0")
    lit(s, "Capital", 52, 38, k)
    s.air("cfe0f4", .95)
    z = s.ground(-12.4, -229)
    out = great_tree(s, -13.4, -232.6, z, 11.5, .85, 21, crown=1.05, low=.34, count=40, blossom=("f0a8c4", "f7c6d8")) if big else []
    return out, lambda a: ink.grade(a, sat=1.10, contrast=1.05, expose=1.03, tint="fff8e4"), sky(p, *sky_, .8, .55, 3)


def woods(s, seed=4, spots=((8.4, -222, 6.2), (-7.0, -223.4, 5.6), (4.8, -233, 7.0), (-4.6, -234, 6.6), (10.8, -226, 7.2), (2.3, -238.5, 7.6), (-9.4, -221, 5.0))):
    return [o for i, (x, y, t) in enumerate(spots) for o in tree(s, x, y, t, seed + i, SPRING_[i % 3])]


def nested(s, f, birds=True, dull=False):
    """The crown on the head of a statue, askew; and a bird has built in it."""
    c = crown(s)
    f.carry(c, "Head", (.030, -.012, 1.665), (5, 17, 0), 1.24)
    if dull:
        c.paint(tint=("a8a860", .15))
    m = c.root.matrix_world.copy()
    before = len(s.mine)
    q = np.random.default_rng(4)
    for k in range(15):
        a = k * 1.7
        stick(s, [m @ V((np.cos(a + t) * (.115 + .012 * np.sin(3 * t)), np.sin(a + t) * .115, .085 + .016 * np.sin(5 * t + k) + .004 * k)) for t in np.linspace(0, 2.2, 7)], .011, ("a57a4a", "8a6238", "c49a62")[k % 3], r1=.007)
    ball(s, m @ V((0, 0, .085)), (.115, .115, .03), "7a5632")
    if birds:
        for k, a in enumerate((.6, 2.2, 3.9)):
            at = m @ V((np.cos(a) * .055, np.sin(a) * .055, .165))
            ball(s, at, .044, "f6e2b8"), ball(s, at + V((.0, .034, .030)), (.020, .024, .017), "f08a3c", detail=1)
            for e in (-1, 1):
                ball(s, at + V((.020 * e, .034, .012)), .0085, "1a1018", detail=1)
    return [c, *s.mine[before:]]


def garland(s, f, i):
    """What the children hung round his neck: a scarf, white here; it takes the colour that player wore."""
    before = len(s.mine)
    m = f.matrix("spine_03") @ f.rig.data.bones["spine_03"].matrix_local.inverted()
    ring = [m @ V((np.cos(a) * .185, .012 + np.sin(a) * .165, 1.425 + .02 * np.sin(2 * a))) for a in np.linspace(0, 6.283, 19)]
    stick(s, ring, .050, "fbf4ea")
    side = 1 if i % 2 == 0 else -1
    for k, (x, long) in enumerate(((.075, .46), (.135, .34))):
        a = [m @ V((x * side, .185 + .020 * k, 1.42 - long * t)) + V((.03 * np.sin(t * 5 + k), 0, 0)) for t in np.linspace(0, 1, 7)]
        data = bpy.data.meshes.new("Scarf")
        w = .050
        data.from_pydata([v + V((d, 0, 0)) for v in a for d in (-w, w)], [], [(2 * j, 2 * j + 1, 2 * j + 3, 2 * j + 2) for j in range(6)])
        mat = bpy.data.materials.new("Scarf")
        data.materials.append(toon(mat, s.look, lin("fbf4ea")))
        s.link(bpy.data.objects.new("Scarf", data))
    return s.mine[before:]


def statues(p, s, moss=.6, crowned_=False, scarves=False, first=None, among=(), tone=None, among_front=(), extra=None):
    """The one to four in stone, always the same quarrel. Somebody alone quarrels with nobody."""
    kept, nest_ = {}, []

    def make(f, i, ghost):
        more = mossy(s, f, 9., moss)
        if i == 0 and crowned_:
            nest_.extend(nested(s, f, crowned_ == "nest", dull=True))
            more += nest_
        if scarves:
            kept[i] = garland(s, f, i)
            for o in kept[i]:
                o.hide_render = True
        if extra:
            more += extra(f, i)
        return more
    got = pairs(p, s, "spring", make=make, after=tone, among=among, first=first, echo=False)
    for i, cloth in kept.items():
        others = [o for (j, _), (f, more) in got.items() if j == i for o in (f, *more)]
        for o in cloth:
            o.hide_render = False
        p.who(1 << i)
        dyed(p, cloth, i + 1, others, tone, come=(0, 0, 1.03))
        for o in cloth:
            o.hide_render = True
    if nest_:                                               # so small a thing would be nothing but ink: once more, with thin lines and in its gold
        f, more = got[0, False]
        a = finish(s.shoot(p.w, p.h, only=nest_, holdout=[f, *(o for o in more if o not in nest_)]), **p.finely({"outer": 1.3, "inner": .22}))
        p.who(1).put(np.dstack([ink.grade(a[..., :3], expose=1.32, tint="fff0c0"), a[..., 3]]), (0, 0, 1.03))
    p.who()
    return got


@scene("EndTown", "still", "Capital")
def still(p, s):
    """The old frame. The wood has the hall; and in the middle of it, in stone, they still quarrel. The hare doesn't mind."""
    in_the_hall(p, s)
    big, tone, heaven = green_hall(p, s, 1.)
    wood = woods(s)
    d = deer(s, 3.6, -219.6, 1.05, 200)
    h = hare(s, .0, -216.75, .95, 100)
    low = [*flowers(s, 0, -214.6, 3.2, .5, 40, 2), *flowers(s, -2.8, -218.6, 2.4, .8, 22, 5), *grass(s, 0, -214.8, 3.4, .7, 70, 3)]
    c = crown(s).at(.1, -227.4, s.ground(.1, -227.4) + .02, tip=14, lean=8, size=2.2).paint(tint=("7f8f5a", .35))
    things = [*big, *wood, *d]
    statues(p, s, .85, tone=tone, among=[*things, c], first=lambda: (p.back([*things, *h, *low, c], tone, come=(0, 0, 1.03), sky=heaven, far=15), p.people(things, tone, come=(0, 0, 1.03), outer=1.2),
                                                                      p.people([c], lambda q: ink.grade(tone(q), expose=1.9, tint="ffe08a"), come=(0, 0, 1.03), outer=.6, inner=.04)),
            extra=lambda f, i: [stick(s, [f.spot("foot_l") + V((.07 * np.sin(k * 1.3), .07 * np.cos(k * 1.3), .085 * k)) for k in range(11)], .013, "4d8a44", r1=.005)])
    p.people(h, tone, come=(0, 0, 1.03), outer=1.)
    p.people(low, tone, come=(0, 0, 1.03), outer=.8, inner=.18)
    p.glow("fff0b0", ((.74, .18), .40, .30))
    p.drift("petal", 28, "ffd0e0", .010, 6)


@scene("EndTown", "tent", "Capital")
def first_tent(p, s):
    """The first people. One tent, one fire; and a child on a chest puts on the statue's head what it has found in the grass."""
    in_the_hall(p, s)
    big, tone, heaven = green_hall(p, s, .92, sky_=("ffe6c0", "93b4ea", "fff4e4"))
    wood = woods(s, 4, ((8.4, -222, 6.2), (4.8, -233, 7.0), (-4.6, -234, 6.6), (10.8, -226, 7.2), (2.3, -238.5, 7.6)))
    t = tent(s, (-5.9, -221.0, s.ground(-5.9, -221.0)), 1.05, 52)
    x, y = -3.55, -218.7
    z = s.ground(x, y)
    fire = [stick(s, [V((x + .32 * np.cos(a), y + .3 * np.sin(a), z)), V((x - .05 * np.cos(a), y, z + .30))], .05, "6b4636") for a in np.linspace(0, 6.283, 6)[:-1]] + [ball(s, (x, y, z + .26 + .14 * k), (.15 - .04 * k, .12, .19), c, glow=1.6) for k, c in enumerate(("f0762c", "ffb63c", "ffe08a"))] + smoke(s, (x, y, z + .95), 5, .22)
    man = folk_(s, "Miller", "Miller_Rest", -4.7, -218.7, (-3.4, -218.0))
    woman = folk_(s, "Baker", "Baker_Rest", 3.75, -217.8, (1, -216))
    chest = [box(s, "Chest", "a5713f", (1.12, -215.98, s.ground(1.4, -215.7) - .05), (1.72, -215.52, s.ground(1.4, -215.7) + .62))]
    low = [*flowers(s, .5, -214.5, 3.4, .4, 26, 2), *grass(s, 0, -214.7, 3.4, .6, 50, 3)]
    kid = child(s, 0, 1.30, -215.74, s.ground(1.4, -215.7) + .62).look((.5, -216.1, 0))
    things = [*big, *wood, *t, *fire, man, woman]

    def hands(f, i):
        return []
    got = statues(p, s, .8, crowned_=True, tone=tone, among=things, first=lambda: (p.back([*things, *chest, kid, *low], tone, come=(0, 0, 1.03), sky=heaven, far=15), p.people(things, tone, come=(0, 0, 1.03), outer=1.3)), extra=hands)
    head = got[0, False][0].spot("Head") + V((0, 0, .24))
    kid.nod(-22)
    for side, q in (("_r", 1), ("_l", -1)):
        kid.reach(side, head + V((.13, .10 * q * -1, .02)), (.7 * q, -.2, -.6)).fingers(side, .2)
    face_of(s, kid, "laugh")
    p.people([*chest, kid], tone, come=(0, 0, 1.03))
    p.people(low, tone, come=(0, 0, 1.03), outer=.8, inner=.18)
    p.glow("ffb040", ((x, y, z + .4), .09, .7))
    p.glow(GOLD, ((.30, .36), .10, .35))


@scene("EndTown", "huts", "Capital")
def huts(p, s):
    """Houses, a garden, washing: and the arm that points to the tree for ever is just right for the line."""
    in_the_hall(p, s)
    mended(s)
    big, tone, heaven = green_hall(p, s, .62, sky_=("f4f4e4", "7fb8ee", "ffffff"))
    homes = [*house(s, (6.4, -224.0, s.ground(6.4, -224)), 24, 3.8, 3.4, 2.3, 1, roof="c8553c", seed=1), *house(s, (-6.2, -225.0, s.ground(-6.2, -225)), -22, 4.0, 3.6, 2.3, 1, roof="c86a44", seed=2), *smoke(s, (5.4, -225.0, 7.0), 5, .30)]
    wood = woods(s, 4, ((10.8, -229, 7.2), (2.3, -238.5, 7.6), (-4.6, -236, 6.6)))
    wash = folk_(s, "Washer", "Washer_HangUp", 4.75, -219.4, (4.2, -220.2))
    man = folk_(s, "Porter", "PorterStand", -3.9, -218.6, (-1, -216))
    fence = [stick(s, [V((x_, -219.9, s.ground(x_, -219.9) - .1)), V((x_, -219.9, s.ground(x_, -219.9) + .72))], .045, "a5815c") for x_ in np.arange(4.6, 7.6, .55)] + [stick(s, [V((4.4, -219.9, s.ground(4.5, -219.9) + h_)), V((7.6, -219.9, s.ground(7.4, -219.9) + h_))], .035, "b8946c") for h_ in (.30, .56)]
    low = [*flowers(s, 5.6, -219.3, 1.2, .35, 20, 2), *flowers(s, .2, -214.5, 3.2, .3, 16, 4)]
    kid = child(s, 1, -.12, -214.7, s.ground(-.12, -214.7)).look((.7, -216.4, 0))
    kid.nod(-16, 6)
    face_of(s, kid, "glad")
    things = [*big, *homes, *wood, man, *fence]
    line = {}

    def hang(f, i):
        if i != 0:
            return []
        a, b = f.spot("hand_l") + V((0, 0, .03)), V((5.6, -220.9, 5.0))
        at = lambda t: a.lerp(b, t) - V((0, 0, .16 * 4 * t * (1 - t)))
        out = [stick(s, [at(u) for u in np.linspace(0, 1, 13)], .012, "f4ecd8")]
        for k, (u, w, h_, c) in enumerate(((.40, .22, .50, "e8607a"), (.53, .28, .46, "fbf4ea"), (.67, .28, .46, "8cc4dc"), (.81, .24, .52, "f6dc7c"))):
            v = at(u)
            d = (b - a).normalized() * w
            out.append(sheet(s, "Wash", c, [v - d, v + d, v + d * .95 - V((.06, .05, h_)), v - d * .95 - V((.03, .05, h_ * 1.06))]))
        return out
    statues(p, s, .55, crowned_="nest", scarves=True, tone=tone, among=things, first=lambda: (p.back([*things, wash, kid, *low], tone, come=(0, 0, 1.03), sky=heaven, far=15), p.people(things, tone, come=(0, 0, 1.03), outer=1.3)), extra=hang)
    p.people([wash], tone, come=(0, 0, 1.03), outer=1.1, inner=.3)
    p.people([kid], tone, come=(0, 0, 1.03))
    p.people(low, tone, come=(0, 0, 1.03), outer=.8, inner=.18)
    p.drift("petal", 18, "ffd0e0", .010, 6)


def mimic(s, k, x, y, to, mirror=False, mood="laugh", high=1.24, back=None):
    """A child that points and scolds as the statues do, and can't keep a straight face."""
    c = child(s, k, x, y, s.ground(x, y)).look((*to, 0))
    c.bow(10).nod(-12, 0)
    near, far = ("_l", "_r") if mirror else ("_r", "_l")
    m = c.root.matrix_world.copy()
    w = 1 if near == "_r" else -1
    c.reach(near, m @ V((.10 * w, .62, high + .10)), (.6 * w, -.3, -1)).fingers(near, .5)
    c.reach(far, m @ V((-.62 * w, -.42, high + .22)), (-.5 * w, -.3, -1)).fingers(far, .5)
    face_of(s, c, mood)
    return c


@scene("EndTown", "square", "Capital")
def square(p, s):
    """The same place, and it is a town. Children stand before them, scold each other as they do, and laugh. Where somebody quarrels with nobody, they take turns."""
    in_the_hall(p, s)
    mended(s)
    big, tone, heaven = green_hall(p, s, .22, .98, sky_=("fdf0d0", "6fb0f0", "ffffff"), haze=("f0f0dc", .55, 22, 110))
    g = lambda x, y: (x, y, s.ground(x, y))
    homes = [*house(s, g(7.6, -223.2), 30, 4.2, 3.8, 2.5, 2, roof="c8553c", seed=1), *house(s, g(4.4, -228.6), 14, 3.9, 3.6, 2.5, 2, wall="f3cfa4", roof="b84a3a", seed=2), *house(s, g(-5.0, -229.6), -12, 4.0, 3.6, 2.5, 2, wall="d3dfc6", roof="c86a44", seed=3), *house(s, g(-8.4, -224.0), -32, 4.2, 3.8, 2.5, 1, roof="c8553c", seed=4),
             *house(s, g(.6, -236), 0, 4.6, 4., 2.6, 3, wall="f4e6cc", roof="5a7a9a", seed=5), *smoke(s, (3.2, -229.6, 13.4), 5, .34), *smoke(s, (-6.6, -224.6, 8.2), 5, .30)]
    trade = [*stall(s, g(4.0, -220.6), 28), *stall(s, g(-4.3, -220.9), -26, "d8674a", ("f6dc7c", "b978c4", "f0a040"))]
    folk = [folk_(s, "Fishmonger", "ShopIdle", 4.7, -221.9, (3, -218)), folk_(s, "Customer", "ShopIdle", 3.0, -219.0, (4.2, -221), .3), folk_(s, "Salter", "ShopIdle", -4.9, -222.1, (-3, -218), .6),
            folk_(s, "Baker", "Baker_Give", -2.9, -219.4, (-4.2, -221)), folk_(s, "Washer", "Washer_Rest", 2.3, -223.4, (3, -221)), folk_(s, "Porter", "PorterStand", -1.6, -223.4, (0, -218)), folk_(s, "Miller", "Miller_Rest", .4, -225.4, (1.3, -222))]
    flags = [*bunting(s, (9.8, -224.2, 7.6), (0.4, -226.8, 7.4), 1.0, 18), *bunting(s, (.4, -226.8, 7.4), (-10.2, -227.8, 7.2), 1.0, 18), stick(s, [V((.4, -226.9, 2.)), V((.4, -226.9, 7.6))], .07, "6b4636")]
    things = [*big, *homes, *trade, *folk, *flags]
    # In front, small: two who scold each other; one who holds his belly.
    kids = [mimic(s, 0, 1.62, -214.55, (0, -214.2)), mimic(s, 3, .72, -214.50, (3, -214.2), True)]
    third = child(s, 2, -1.75, -214.75, s.ground(-1.7, -214.7)).look((.4, -212.6, 0))
    third.bow(20).nod(-22, 10)
    for side, q in (("_r", 1), ("_l", -1)):
        third.reach(side, third.root.matrix_world @ V((.10 * q, .20, .98)), (.9 * q, 0, -.4)).fingers(side, .3)
    face_of(s, third, "laugh")
    turn = mimic(s, 4, HX - .56, HY + .02, (HX + 6, HY + 1.7), True, high=1.62)        # alone: somebody has to be the other one
    line_ = [child(s, 1, -1.52, -215.9, s.ground(-1.5, -215.9)).look((.4, -215.6, 0)), child(s, 5, -2.12, -216.0, s.ground(-2.1, -216)).look((-.4, -215.4, 0))]
    for k, c in enumerate(line_):
        c.nod(-8, 10 * k)
        face_of(s, c, ("laugh", "glad")[k])
    front = [*flowers(s, -3.2, -214.3, .7, .3, 12, 2)]
    every = [*things, *kids, third, turn, *line_, *front]
    away = absent([turn, *line_])
    statues(p, s, .45, crowned_="nest", scarves=True, tone=tone, among=things, first=lambda: (p.back([*things, *kids, third, *front], tone, come=(0, 0, 1.03), sky=heaven, far=15), p.people(things, tone, come=(0, 0, 1.03), outer=1.3)))
    away()
    p.who(1, 2).shade([turn, *line_], every[:len(things)])
    p.people([turn, *line_], tone, come=(0, 0, 1.03))
    p.who()
    p.people([*kids, third], tone, come=(0, 0, 1.03))
    p.people(front, tone, come=(0, 0, 1.03), outer=.9)
    p.people([o for i, (a, r) in enumerate((((3.4, -219, 6.6), .24), ((2.6, -219, 7.0), .22), ((-3.2, -220, 6.4), .22))) for o in bird(s, a, r, 200 - 50 * i, up=(.8, .3, .6)[i])], tone, come=(.04, -.03, 1.), outer=1.)
    p.glow("fff0b0", ((.74, .10), .40, .28))
    p.drift("petal", 34, "ffd0e0", .008, 6, come=(.08, -.02, 1.08))


@scene("EndTown", "nest", "Capital")
def nest(p, s):
    """The crown, close, at last good for something."""
    big, tone, heaven = green_hall(p, s, .3, 1.1, sky_=("ffe2b8", "8ab4ec", "fff4e4"), big=False)
    f = quarrel(s, 0, "spring")[0]
    more = [*mossy(s, f, 9., .6), *nested(s, f, True)]
    cloth = garland(s, f, 0)
    h = f.spot("Head") + V((0, 0, .16))
    p.eye(s, h + V((-1.05, 1.35, .22)), h + V((-.09, 0, .05)), 38)
    mother = bird(s, h + V((-.36, .10, .20)), .12, 0, "f2c24c", True, "d8963a", .9)
    p.back([f, *more, *cloth, *mother], tone, come=(0, 0, 1.05), sky=heaven, far=10)
    p.people([f, *more], tone, come=(0, 0, 1.03), outer=2.)
    dyed(p, cloth, 1, [f, *more], tone, come=(0, 0, 1.03))
    p.people(mother, tone, come=(-.06, .05, 1.0), outer=1.8, land=False)
    p.glow("fff0b0", ((.80, .12), .40, .34))
