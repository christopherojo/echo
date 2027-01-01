"""
The king and those who guarded him, on the pages from the Tangled Mile to the Old Capital (the first six are in kings_a.py): each time a guard has
fallen, one moment the two of them had. They are violet as every memory is; only fire and his crown keep their gold.
Between them three small scenes from everybody's life go on telling what an echo is.
"""
import numpy as np

import inkkit as ink
from inkkit import F
from drawing import finish
from journey import from_behind, rope, shard, shine, stand, the_map, wright
from kings_a import aside, cut, grip_strip, half, ribbon, TAIL
from opening import chamber
from memories import MOON, put_crown, remembered_as, token, turned, veil
from plants import ball
from folk import face_of, KIDS, on_head, one
from scenes import BOOK, faced, GOLD, golden, guard, hood, king, lit, look, lost, put_on, scene, sheet, sky, slung, stick, thorns, V, wield
from stagekit import bpy, CAST, CLIPS, game, lin, Matrix
from endings import kite
from faces import bare as unmasked

HIM = lambda q: ink.grade(q, expose=1.10, sat=.75, tint="dcc4ff")
THEM = lambda q: ink.grade(q, expose=1.10, sat=.60, tint="dcc4ff")
KITE = lambda q: ink.grade(q, expose=1.12, sat=1.10)           # in every memory the one thing with all its colours
VIOLET = lambda q: ink.grade(q, expose=1.0, sat=1.15, tint="cfa8ff")


class Place:
    """Places as the camera sees them: u to its right, d away from it, h up, from a middle on the ground."""

    def __init__(self, eye, middle):
        self.m = V(middle)
        self.d = V((self.m.x - eye[0], self.m.y - eye[1], 0)).normalized()
        self.r = V((self.d.y, -self.d.x, 0))

    def __call__(self, u, d=0., h=0.):
        return self.m + self.r * u + self.d * d + V((0, 0, h))

    def way(self, u, d=0., h=0.):
        return (self.r * u + self.d * d + V((0, 0, h))).normalized()


def bare(f, *bones):
    """Without what it has worn only since the crown broke: a splinter, a halo."""
    for n in bones:
        f.rig.pose.bones[n].scale = (.001, .001, .001)
    bpy.context.view_layer.update()
    return f


def clasp(p, s, n, at=(.075, .80), size=.20):
    """As memories.token, for the clasps that the three guards on the way had kept: 10 the drummer's, 11 the cablewright's, 12 the ferrywoman's."""
    eye, turn = s.cam.matrix_world.translation.copy(), s.cam.matrix_world.to_3x3()
    wide, far = np.tan(s.cam.data.angle_x / 2), 1.2
    u, v = p.on(at)
    spot = eye + turn @ V(((u * 2 - 1) * wide * far, (1 - v * 2) * wide * far * p.h / p.w, -far))
    c = s.cast("Clasps").show(f"Clasp_{n}")
    o = next(m for m in c.meshes if m.name.startswith(f"Clasp_{n}"))
    q = [o.matrix_world @ V(v) for v in o.bound_box]
    mid = sum(q, V()) / 8
    high = 2 * wide * far * p.h / p.w / p.rest * size * 1.25 / max(max(v[i] for v in q) - min(v[i] for v in q) for i in range(3))
    ahead = turn @ V((0, 0, 1))
    yaw = np.arctan2(ahead.y, ahead.x) - np.arctan2(mid.y, mid.x)
    c.root.matrix_world = Matrix.Translation(spot) @ Matrix.Rotation(np.radians(9), 4, ahead) @ Matrix.Rotation(yaw, 4, "Z") @ Matrix.Scale(high, 4) @ Matrix.Translation(-mid)
    bpy.context.view_layer.update()
    s.lamp(eye + turn @ V((0, .1, -.3)), "ffe2b0", 1.5 * far, .1, shadow=False)
    p.glow(GOLD, (at, size * .7, .6), alpha=(.3, 1))
    p.people([c], lambda q: ink.grade(golden(q), expose=1.), land=False, come=(-.02, -.03, 1.05), outer=1.8)
    return p


# The cablewright and the ferrywoman have bones that hang on nothing but the ground: what belongs together has to be told.
HANGS = dict(Hip=("Torso", "Thigh", "Tail"), Torso=("Head", "Upper", "Wheel", "Pin", "Flap", "Mid", "Reed", "Yoke", "Lead"), Head=("Braid", "Plait"), Upper=("Lower",), Lower=("Hand",), Hand=("Fingers", "Thumb"), Fingers=("Tips",), Thigh=("Shin",), Shin=("Boot",))


def under(f, bone):
    """The bone and everything that goes with it."""
    kind, _, side = bone.partition("_")
    out = [bone]
    for k in HANGS.get(kind, ()):
        for b in f.rig.pose.bones:
            if b.name.startswith(k) and (not side or b.name.endswith("_" + side)):
                out += [n for n in under(f, b.name) if n not in out]
    return out


def swing(f, bone, r):
    """Turns a bone, and all that hangs on it, about its own place."""
    at, back = f.spot(bone), f.rig.matrix_world.inverted()
    r = Matrix.Translation(at) @ r.to_4x4() @ Matrix.Translation(-at)
    new = {n: back @ r @ f.matrix(n) for n in under(f, bone)}
    for n, m in new.items():
        f.rig.pose.bones[n].matrix = m
    bpy.context.view_layer.update()
    return f


def bend(f, bone, axis, degrees):
    """axis: in the figure's own axes, as Figure.turn."""
    return swing(f, bone, Matrix.Rotation(np.radians(degrees), 3, f._axes() @ V(axis)))


def arm(f, side, goal, pole=(0, -.4, -1), way=None):
    """As Figure.reach. way: where the hand points then (world)."""
    a, b, c = (n + side for n in ("Upper", "Lower", "Hand"))
    goal, p0, p1, p2 = V(goal), f.spot(a), f.spot(b), f.spot(c)
    l1, l2, d = (p1 - p0).length, (p2 - p1).length, goal - p0
    far = max(abs(l1 - l2) * 1.01, min(d.length, (l1 + l2) * .999))
    d.normalize()
    q = f._axes() @ V(pole)
    q = (q - d * q.dot(d)).normalized()
    k = (l1 * l1 + far * far - l2 * l2) / (2 * far)
    swing(f, a, (f.spot(b) - f.spot(a)).rotation_difference(d * k + q * max(0., l1 * l1 - k * k) ** .5).to_matrix())
    swing(f, b, (f.spot(c) - f.spot(b)).rotation_difference(p0 + d * far - f.spot(b)).to_matrix())
    if way is not None:
        swing(f, c, (f.spot("Fingers" + side) - f.spot(c)).rotation_difference(V(way)).to_matrix())
    return f


def opened_hand(f, side):
    """The fingers go on along the hand."""
    a, b, c = (f.spot(n + side) for n in ("Hand", "Fingers", "Tips"))
    turn = (c - b).rotation_difference(b - a)
    swing(f, "Fingers" + side, turn.to_matrix())
    return swing(f, "Tips" + side, Matrix.Rotation(np.radians(72), 3, turn.axis))


def away(things):
    """What was built for one moment only goes again."""
    for t in things:
        for o in t.objects if hasattr(t, "objects") else [t]:
            o.hide_render = True


def moment(p, s, things, figures, land=remembered_as, gold=(), again=HIM, small=(), edge=1.7, echoes=(), pale=(), bright=()):
    """One moment of a picture whole, land and figures, so that another can come over it. gold: what keeps its own light. small: who stands far off, with thin ink. edge: the ink round things. echoes: who is only remembered, among the living. pale: dark animals in a dark room. bright: what keeps all its colours, the kite."""
    everybody = [*small, *things, *figures, *gold, *echoes, *pale, *bright]
    a = finish(s.shoot(p.w, p.h, behind=everybody), **p.finely(dict(bg="000000", brush=3.2, outer=1.1, inner=.6, far=45, haze=getattr(s, "haze", None))))
    a = land(a)
    walls = [o for o in s.land if not o.hide_render and o.type == "MESH"]
    for some, tone, line in ((small, THEM, .7), (things, remembered_as, edge), (figures, again, 1.7), (gold, golden, 1.7), (echoes, VIOLET, 1.7), (pale, lambda q: ink.grade(q, expose=1.6, sat=.65, tint="dcc4ff"), 1.4), (bright, KITE, 1.4)):
        if some:
            rest = [t for t in everybody if t not in some]
            q = finish(s.shoot(p.w, p.h, only=some, holdout=[*walls, *(o for t in rest for o in (t.objects if hasattr(t, "objects") else [t]))]), **p.finely(dict(outer=line, inner=line / 2)))
            a = ink.over(a, np.dstack([tone(q[..., :3]), q[..., 3] * (.92 if some is echoes else 1)]))
    return a


# ---- the ram's: wound like a clock, and the pass is shut -------------------------------------------------------------------
def big_key(s, at, out, turn, size=1.):
    """What winds a clock, its shaft in `at`, sticking out along `out`; turn: how far it is turned (degrees). -> its parts, where the two hands hold it"""
    at, out = V(at), V(out).normalized()
    up = V((0, 0, 1))
    side = up.cross(out).normalized()
    a = np.radians(turn)
    along = side * np.cos(a) + up * np.sin(a)
    over = out.cross(along).normalized()
    end = at + out * .34 * size
    parts, colour = [stick(s, [at, end], .040 * size, "d9a445"), ball(s, at + out * .05, .085 * size, "8d6a2c")], "f2c25a"
    grips = []
    for k in (-1, 1):
        c = end + along * .19 * size * k
        parts.append(stick(s, [c + (along * np.cos(w) * .155 + over * np.sin(w) * .125) * size for w in np.linspace(0, 6.283, 25)], .034 * size, colour))
        grips.append(c)
    return parts, grips


def grate(s, x, y, half, low, spring, ground, n=9):
    """A gate of bars that comes down in a round arch; low: how high its points hang over the ground."""
    out, high = [], lambda q: spring + max(0., half * half - (q - x) ** 2) ** .5
    for q in np.linspace(x - half * .92, x + half * .92, n):
        top = high(q)
        out += [stick(s, [(q, y, ground + low + .38), (q, y, top)], .085, "4a4258"), stick(s, [(q, y, ground + low + .40), (q, y, ground + low)], .12, "d9a445", r1=.01)]
    z = ground + low + .75
    while z < spring + half * .9:
        r = half if z < spring else max(0., half * half - (z - spring) ** 2) ** .5
        out.append(stick(s, [(x - r * .95, y + .05, z), (x + r * .95, y + .05, z)], .06, "3a3348"))
        z += .82
    return out


@scene("TangledMile", "king", "Pass")
def the_pass_shut(p, s):
    """He winds the ram's horn like a clock, and with every turn the gate of the pass comes down behind the drummer's company: their lights are far beyond."""
    x, y = -32.95, -107.3
    z = s.ground(-32, -107)
    p.eye(s, (x + 1.35, y + 6.1, z + 1.72), (x + 1.25, y, z + 1.50), 52)
    s.without("BP_Lump", "BP_Glow")
    lit(s, "Pass", 48, 32, .9)
    r = bare(s.cast("Ram").clip("Idle", share=.1), "crown").at(x, y, z, yaw=-80, size=1.25)
    heart = r.spot("coil_l")
    k, c = king(s, age=3)
    k.at(heart.x - .86, heart.y + .55, z).look((heart.x + .2, heart.y + .95, 0)).bow(5).nod(4, 20)
    stance = {n: b.matrix_basis.copy() for n, b in k.rig.pose.bones.items()}
    drummer = s.cast("Drummer").hide("WarDrum").clip("March", share=.3)
    troop = [s.cast("Gold", tint=("b48cff", .5, "MULTIPLY")).clip("Watch", share=.5) for _ in range(5)]
    slope = [(.395, .335), (.425, .300), (.455, .272), (.430, .238), (.400, .205), (.372, .172), (.352, .135)]
    for step, (turn, low, gone, lights) in enumerate(((-34, 2.75, 0., 2), (8, 1.45, 2.0, 4), (50, 0., 4.2, 7))):
        gate = grate(s, -30., -120.6, 2.85, low, 17.4, 13.5)
        key, grips = big_key(s, heart + V((0, .30, 0)), (-.18, 1, .05), turn, 1.02)
        for n, b in k.rig.pose.bones.items():
            b.matrix_basis = stance[n]
        upper, lower = sorted(grips, key=lambda q: -q.z)
        for side, q, pole in (("_r", upper, (.7, -.2, -.6)), ("_l", lower, (-.6, -.3, -.9))):
            k.reach(side, q + V((-.22, .05, 0)), pole).palm(side, (1, -.1, .1), (0, -1, 0), own=False).fingers(side, .45)
        put_on(k, c)
        drummer.at(-29.9, -123.6 - gone, 13.5, yaw=180)
        for i, f in enumerate(troop):
            f.at(-31.3 + (i % 2) * 2.9 - (i // 2) * .25, -125.2 - gone - (i // 2) * 2.1, 13.5, yaw=180)
        p.painting(moment(p, s, gate, [r, *key, k], gold=[c], small=[drummer, *troop]), come=(0, 0, 1.05), when=None if step == 0 else (.30 * step, .30 * step + .05))
        p.glow("ffc060", *((q, .016, 1.) for q in slope[:lights]), when=None if step == 0 else (.30 * step, .30 * step + .05))
        away(gate + key)
    p.glow(GOLD, (heart + V((0, .5, 0)), .10, .35), alpha=(.2, 1))
    token(p, s, 5, (.075, .80), .20), veil(p, 21)


# ---- what an echo is: the smith's blow --------------------------------------------------------------------------------------
def anvil(s, at, along):
    """On its block, about waist high; its horn points along `along`. -> parts, the middle of its face"""
    at, a, up = V(at), V(along).normalized(), V((0, 0, 1))
    b = up.cross(a)
    on = lambda u, v, h: at + a * u + b * v + up * h
    iron, light = "565068", "8d88a4"
    out = [stick(s, [on(0, 0, lo), on(0, 0, hi)], r, c) for lo, hi, r, c in ((0, .46, .27, "8a5a40"), (.12, .17, .285, "5d4a52"), (.37, .42, .285, "5d4a52"))]
    out += [stick(s, [on(0, 0, .46), on(0, 0, .56)], .20, iron, r1=.13), stick(s, [on(0, 0, .56), on(0, 0, .68)], .12, iron, r1=.17)]
    top = [on(u, v, .84) for u, v in ((-.30, -.13), (.26, -.13), (.26, .13), (-.30, .13))]
    low = [on(u, v, .66) for u, v in ((-.27, -.11), (.23, -.11), (.23, .11), (-.27, .11))]
    out += [sheet(s, "Face", light, top), *(sheet(s, "Side", iron, [low[i], low[(i + 1) % 4], top[(i + 1) % 4], top[i]]) for i in range(4))]
    return out + [stick(s, [on(.24, 0, .77), on(.62, 0, .82)], .085, iron, r1=.012)], on(-.02, 0, .84)


def hammer(s, hold, head, flat, wood="a4714c", iron="6d6880", light="a9a4bd"):
    """hold: the end in the hand; head: where the iron is; flat: along which way the iron lies."""
    hold, head, flat = V(hold), V(head), V(flat).normalized()
    back = hold + (hold - head).normalized() * .16
    return [stick(s, [back, head], .022, wood), stick(s, [head - flat * .13, head + flat * .13], .070, iron), stick(s, [head + flat * .125, head + flat * .145], .078, light)]


def strikes(s, f, face, down, side, **paint):
    """The smith with the hammer: raised far back over the shoulder, or on the anvil. `side` is the way he looks. -> the hammer"""
    up = V((0, 0, 1))
    right = side.cross(up).normalized()
    if down:
        f.bow(24, twist=10).nod(8)
        head = face + up * .09
        hold = head - side * .46 + up * .20 + right * .10
        f.reach("_r", hold, (.6, -.8, -.3)).palm("_r", side * .8 - up * .3, -right, own=False).fingers("_r", .95)
        return hammer(s, f.spot("hand_r") + side * .07, head, up, **paint)
    f.bow(-10, twist=-16).nod(12)
    hold = f.spot("Head") + right * .30 - side * .12 + up * .34
    f.reach("_r", hold, (.8, .5, -.2)).palm("_r", up, -right, own=False).fingers("_r", .95)
    grip = f.spot("hand_r") + up * .07
    return hammer(s, grip, grip + up * .26 - side * .40, side * .55 + up * .85, **paint)


@scene("Ashforge", "echo", "Forge")
def the_second_blow(p, s):
    """The smith strikes; a moment later his own violet shape strikes the same blow. On the anvil lies a splinter of the crown: near it echoes are strong enough."""
    x, y = -19.6, -100.5
    z = s.ground(x, y)
    m = V((x, y, z))
    eye = m + V((3.9, .25, 1.55))
    ahead = m - eye
    ahead.z = 0
    ahead.normalize()
    r = V((ahead.y, -ahead.x, 0))
    p.eye(s, eye, m + r * .06 + V((0, 0, 1.36)), 48)
    lit(s, "Forge", 50, 35)
    block, face = anvil(s, m + r * .70, r)
    s.lamp(face + V((0, 0, .5)) - ahead * .5, "ffb050", 40, .2, shadow=False)
    side = (r + ahead * .12).normalized()
    on = face + V((0, 0, .13)) + r * .19
    gem = shard(s, 5, on, 1.15, tilt=-14)

    def man(down, back=0., aside=0., iron={}, **paint):
        f = s.cast("Porter", **paint).clip("Rake", share=.3)
        f.at(*(m - r * (.50 - aside) + ahead * back)).look(m + side * 9 + ahead * back)
        return f, strikes(s, f, face - r * .10, down, side, **iron)
    own = lambda q: q
    a, h = man(True)
    first = moment(p, s, [], [a, *h, *block], land=own, gold=[gem], again=own)
    p.painting(first, come=(0, 0, 1.05))
    hit = face + V((0, 0, .10)) - r * .10
    p.glow("ffc060", (hit, .13, .9), when=(0, .08))
    away([a, *h])
    a, h = man(False)
    p.painting(moment(p, s, [], [a, *h, *block], land=own, gold=[gem], again=own), come=(0, 0, 1.05), when=(.26, .32))
    e, g = man(True, .50, .24, dict(wood="b48cff", iron="8d5fe0", light="d9c2ff"), ghost="a272f2")
    p.people([e, *g], lambda q: ink.grade(q, expose=1.0, sat=1.15, tint="cfa8ff"), come=(-.012, 0, 1.05), when=(.50, .58), alpha=(.94, .94))
    p.glow("c9a0ff", (hit, .15, .8), (e.spot("Head"), .14, .30), when=(.52, .58))
    shine(p, [gem], on, .06, .7, come=(0, 0, 1.05))
    p.drift("ember", 26, "ffb060", .008, 9, come=(.02, -.04, 1.12), add=True)


# ---- the pangolin's: bread, and then a sword --------------------------------------------------------------------------------
def oven(s, at, on, r=.42):
    """The mouth of a kiln, looking at the camera: stones round the dark. -> its parts"""
    ring = lambda k, a, d=0.: at + on.r * np.cos(a) * k + V((0, 0, np.sin(a) * k * 1.12)) - on.d * d
    parts = [sheet(s, "Dark", "4a1418", [ring(r, a, .03) for a in np.linspace(0, np.pi, 17)])]
    for i in range(9):
        a = np.pi * (i + .5) / 9
        q = [ring(r * .98, a - .155, .06), ring(r * 1.38, a - .155, .06), ring(r * 1.38, a + .155, .06), ring(r * .98, a + .155, .06)]
        parts.append(sheet(s, "Stone", ("c98a68", "b87556", "a96a50")[i % 3], q))
    return parts + [stick(s, [at - on.r * r * 1.5 - on.d * .10 - V((0, 0, .06)), at + on.r * r * 1.5 - on.d * .10 - V((0, 0, .06))], .075, "8d5a48")]


def flames(s, at, on, wide, tall, seed=0, colours=("e2521a", "ff9a2c", "ffe08a"), d=.04):
    """Three tongues of fire behind each other, each in one colour."""
    q, out = np.random.default_rng(seed), []
    for i, c in enumerate(colours):
        k, n = 1 - .24 * i, 5 - i
        top = [(-wide * k, 0.)]
        for j in range(n):
            u = -wide * k + 2 * wide * k * (j + .5) / n
            h = tall * k * (1 - .55 * abs(u / wide) ** 2) * q.uniform(.80, 1.05)
            top += [(u + q.uniform(-.03, .03) * wide, h), (u + wide * k / n, h * q.uniform(.45, .60) if j < n - 1 else 0.)]
        out.append(sheet(s, "Fire", c, [at + on.r * u + V((0, 0, h)) - on.d * (d + .012 * i) for u, h in top], glow=1.2 + .3 * i))
    return out


def loaf(s, at, size=.13):
    return [ball(s, at, (size * 1.35, size * 1.0, size * .72), "d98f45", detail=3), ball(s, V(at) + V((0, 0, size * .36)), (size * .95, size * .72, size * .44), "efb666", detail=3)]


def new_sword(s, hot=False):
    """Your sword as it was before it broke: the same outline, plain steel. -> what to move it by, its parts; hot: its front half glows"""
    l, r, top, low = -.088, .072, 1.0, .865
    root = s.link(bpy.data.objects.new("New sword", None))
    parts = [sheet(s, "Blade", "dfe4f4", [(l, 0, .02), (r, 0, .02), (r, 0, low), (l, 0, top)]), stick(s, [(r - .030, -.016, .04), (r - .030, -.016, low - .03)], .006, "a9b0cc"),
             stick(s, [(-.145, 0, -.012), (0, 0, .018), (.135, 0, -.012)], .030, "e2ac48"), stick(s, [(0, 0, -.03), (0, 0, -.27)], .023, "6b3f34"), ball(s, (0, 0, -.30), .040, "e2ac48")]
    if hot:
        parts.append(sheet(s, "Blade", "ffb24a", [(l, -.016, .40), (0, -.016, .30), (r, -.016, .40), (r, -.016, low), (l, -.016, top)], glow=1.5))
        parts.append(sheet(s, "Blade", "fff2c4", [(l + .02, -.022, .62), (0, -.022, .52), (r - .02, -.022, .62), (r - .02, -.022, low - .01), (l + .02, -.022, top - .05)], glow=1.8))
    for o in parts:
        o.parent = root
    return root, parts


@scene("LastSpan", "king", "Forge")
def bread_and_sword(p, s):
    """A whole town baked its bread in the pangolin and warmed its hands. Then the king came and put a sword into the fire instead."""
    m = V((-6.4, -46.6, s.ground(-6.4, -46.6)))
    eye = V((-1.2, -43.2, m.z + 1.62))
    on = Place(eye, m)
    p.eye(s, eye, on(-.05, 0, 1.36), 56)
    lit(s, "Forge", 50, 22, .55)
    s.lamp(on(0, -.9, 1.3), "ff9a3c", 95, .3)
    a = bare(s.cast("Pangolin").clip("Idle", share=.3)).at(*on(-.1, .9), size=1.9).look(on(-9, .5))
    mouth = on(0, 0, .98)
    stones = oven(s, mouth, on, .46)
    k, c = king(s, age=4)
    for step in (0, 1):
        k.clip("Idle").at(*on(1.66 if step == 0 else 1.60, -.60)).look(on(0, -1.35)).bow(2 + 8 * step).nod(2 + 6 * step, -4)
        blade, steel = new_sword(s, bool(step))
        if step == 0:
            wield(k, blade, on(1.20, -.98, 1.22), on.way(-.10, 0, 1), flat=-on.d, hands="r")
        else:
            wield(k, blade, on(1.08, -.74, 1.17), on.way(-1, .52, .0), flat=-on.d + V((0, 0, .35)), hands="rl")
        put_on(k, c)
        b = s.cast("Fishmonger").clip("FishServe", share=.2).hide("Fish").at(*on(-1.45 - .30 * step, -.45 - .1 * step)).look(on(.6 if step == 0 else 2.4, -1.0)).nod(8 - 10 * step)
        tip = on(-.10, -.10, 1.13) if step == 0 else on(-1.02, -.95, 1.36)
        end = b.spot("spine_02") + (on.way(.55, -.42) * .30) - V((0, 0, .02))
        way = (tip - end).normalized()
        b.reach("_r", end + way * .12, (.6, -.6, -.6)).fingers("_r", .8)
        b.reach("_l", end + way * .46, (-.6, -.3, -.9)).fingers("_l", .8)
        peel = [stick(s, [end - way * .10, tip - way * .16], .020, "c79a68"), ball(s, tip, (.22, .22, .016), "d8b07c", detail=3), *loaf(s, tip + V((0, 0, .09)))]
        kid = small(s, 2, on(-.74 - .30 * step, -1.25), 1.05).look(on(.10, -.75) if step == 0 else on(1.4, -2.3))
        if step == 0:
            for q, u in (("_r", 1), ("_l", -1)):
                kid.reach(q, (.13 * u, .40, 1.32), (.5 * u, -.3, -1), own=True).palm(q, (.1 * u, .5, 1), (0, 1, -.2)).fingers(q, .05)
        else:
            kid.reach("_r", b.spot("pelvis") + V((0, 0, .12)) - on.d * .20, (-.2, -.7, -.6)).fingers("_r", .6)
        face_of(s, hair(s, kid), "laugh" if step == 0 else "fear")
        fire = flames(s, mouth, on, .43, .44, 3) if step == 0 else flames(s, mouth, on, .45, .60, 4, ("ff7a22", "ffb848", "ffe9a8"))
        p.painting(moment(p, s, [], [a, *stones, b, *peel, kid, k, *steel[:5]], gold=[c, *fire, *steel[5:]], again=THEM), come=(0, 0, 1.05), when=None if step == 0 else (.42, .52))
        away([*steel, b, kid, *peel, *fire])
    p.glow("ffb050", (mouth + V((0, 0, .2)), .15, .40), alpha=(.6, 1))
    p.glow("ffc878", (mouth + V((0, 0, .2)), .22, .30), when=(.44, .56))
    p.drift("ember", 30, "ffb060", .008, 9, come=(.02, -.05, 1.12), add=True)
    token(p, s, 6, (.075, .80), .20), veil(p, 22)


# ---- the cablewright's: two stands -----------------------------------------------------------------------------------------
def platform(s, at, high=.22, r=.62, cloth="a93a48"):
    """A low round stand with a cloth round it, as for somebody who is to be seen by all."""
    at, up = V(at), V((0, 0, 1))
    return [stick(s, [at, at + up * high], r, "8a6a58"), stick(s, [at + up * .05, at + up * (high - .07)], r + .03, cloth), stick(s, [at + up * (high - .07), at + up * (high + .01)], r + .06, "d9a445"), stick(s, [at + up * high, at + up * (high + .03)], r - .02, "c9b0a4")]


def bunting(s, a, b, sag=.5, n=9, seed=0, colours=("e8584a", "ffd27a", "f4ece0", "7fc4e6")):
    a, b = V(a), V(b)
    at = lambda t: a.lerp(b, t) - V((0, 0, sag * 4 * t * (1 - t)))
    side = (b - a).normalized()
    out = [stick(s, [at(t) for t in np.linspace(0, 1, 25)], .012, "4a3a5c")]
    for i in range(n):
        q = at((i + .5) / n)
        out.append(sheet(s, "Flag", colours[(i + seed) % len(colours)], [q - side * .15, q + side * .15, q - V((0, 0, .36)) + side * .03 * (-1) ** i]))
    return out


@scene("Fenlight", "king", "Span")
def two_stands(p, s):
    """The great bridge is opened: the king and the man who built it shake hands over its last cable. And the same two stands later: his is empty, and the knife lies at the cable."""
    m = V((0, -122.6, s.ground(0, -122.6)))
    eye = m + V((.15, 6.0, 1.55))
    on = Place(eye, m)
    s.without("Cable")
    p.eye(s, eye, on(0, 0, 1.42), 62)
    ends = on(-7, -.25, 2.6), on(7, -.25, 2.6)
    line = [ends[0].lerp(ends[1], t) - V((0, 0, 1.70 * 4 * t * (1 - t))) for t in np.linspace(0, 1, 25)]
    cable = rope(s, line, .070, "c3c7dc")
    stands = [*platform(s, on(-.80, .85)), *platform(s, on(.80, .85))]

    # The day itself.
    lit(s, "Span", 48, 34, 1.05)
    sun = s.mine[-1]
    k, c = king(s, age=4)
    k.at(*on(-.44, .85, .25)).look(on(4, .20)).bow(5).nod(3, -30)
    w = wright(s, "LetGo", 60).at(*on(.50, .85, .25)).look(on(-4, .10))
    hands = on(.0, .62, 1.47)
    bend(w, "Head", (0, 0, 1), 18)
    k.reach("_r", hands + on.r * .11, (.4, -.4, -1)).palm("_r", on.way(1, 0, .05), on.d, own=False).fingers("_r", .45)
    arm(w, "_r", hands + on.r * .05 - V((0, 0, .01)) + on.d * .03, (.4, -.4, -1), on.way(-1, 0, .02))
    put_on(k, c)
    flags = [*bunting(s, on(-4.6, 2.2, 4.0), on(.1, 2.6, 3.7), .5, 10), *bunting(s, on(.1, 2.6, 3.7), on(4.6, 2.2, 4.0), .5, 10, 2)]
    aside(p, s, -1)
    a = moment(p, s, [], [*cable, *stands, *flags, k, w], gold=[c])
    p.painting(cut(a, half(p, True)), come=(0, 0, 1.0))

    # What came of it.
    away([k, c, w, *flags])
    w = wright(s, "LetGo", 60).at(*on(.62, .38, .25)).look(on(-.7, -2.2))
    bend(bend(w, "Torso", (1, 0, 0), -26), "Head", (1, 0, 0), -14)
    at = V(min(line, key=lambda q: abs((q - m).dot(on.r) + .02)))
    grip = at - on.d * .12 + on.r * .22 + V((0, 0, .30))
    way = on.way(-.58, 0, -.82)
    arm(w, "_r", grip - way * .05 + on.r * .05 + V((0, 0, .03)), (.6, -.4, -.8), way)
    arm(w, "_l", at + on.r * .62 + V((0, 0, .12)), (-.6, -.4, -.8), on.way(-.3, -.6, -.5))
    over = on.way(-.82, 0, .58)
    q = lambda a, b: grip + way * a + over * b - on.d * .01
    blade = [stick(s, [grip - way * .12, grip + way * .10], .030, "5a3a34"), sheet(s, "Knife", "f2f5ff", [q(.08, -.03), q(.08, .05), q(.36, .09), q(.56, .10), q(.62, .02), q(.50, -.07), q(.30, -.085), q(.16, -.075)])]
    aside(p, s, 1)
    a = moment(p, s, [], [*cable, *stands, w, *blade], land=lambda q: ink.grade(remembered_as(q), expose=.7))
    p.painting(cut(a, half(p, False)), come=(0, 0, 1.0), when=(.40, .52))
    aside(p, s, 0)
    p.glow(GOLD, ((.24, .30), .20, .30), alpha=(.2, 1))
    p.drift("mote", 26, "f0d8ff", .005, 5, come=(.03, -.05, 1.12), add=True)
    clasp(p, s, 11, (.065, .84), .16), veil(p, 23, .11)


# ---- what an echo is: the one who stopped -----------------------------------------------------------------------------------
def small(s, k, at, size=1., ghost=None):
    """A child as folk.child, still without the hair that goes on when it stands as it should (`hair`). ghost: only remembered."""
    f = one(s, head=1.32, **KIDS[k])
    f.age, f.kid = "boy", k
    f.at(*at, size=.66 * size)
    return f.paint(ghost=ghost) if ghost else f


def hair(s, f, colour=None, brow=1.69):
    """brow: none hangs lower than this before its face."""
    q, colour = np.random.default_rng(3 + f.kid), colour or KIDS[f.kid]["hair"]

    def make():
        for i in range(17):
            a, up = i * 2.4, (i + .5) / 17
            r = np.sqrt(1 - (up * .96) ** 2)
            x, y, z = .100 * r * np.sin(a), -.012 + .100 * r * np.cos(a), 1.618 + .100 * up
            if not (y > .030 and z < brow):
                ball(s, (x, y, z), q.uniform(.034, .046), colour, detail=2, rough=.10, seed=3 + f.kid + i)
    return on_head(s, f, make)


def wide_awake(s, f):
    """Large open eyes that look straight ahead, and a small mouth."""
    def make():
        for k in (-1, 1):
            ball(s, (.035 * k, .088, 1.606), (.0115, .009, .0175), "2a1820")
            ball(s, (.035 * k + .004, .098, 1.614), (.0052, .004, .0062), "ffffff", glow=1.)
            stick(s, [V((.016 * k, .098, 1.652)), V((.036 * k, .096, 1.660)), V((.060 * k, .078, 1.650))], .0055, "2a1820", r1=.0036)
        stick(s, [V((x, .094 - 6 * x * x, 1.532 + .010 * ((x / .026) ** 2 - .5))) for x in (-.026, -.014, 0, .014, .026)], .0048, "7a2c30", r1=.0040)
    return on_head(s, f, make)


def strides(f, far=24, swing_=20):
    """In the middle of a step, for whoever has no clip for walking."""
    for side, k in (("_r", 1), ("_l", -1)):
        f.turn("thigh" + side, (1, 0, 0), far * k)
        f.turn("calf" + side, (1, 0, 0), -10 if k > 0 else -22)
        f.turn("upperarm" + side, (1, 0, 0), -swing_ * k)
    return f


@scene("Fenlight", "echo", "Fen")
def the_one_who_stopped(p, s):
    """A row of echoes on their old way over the market, all with the same step and without a face. One child has stopped, has eyes, and looks at us."""
    m = V((-11.2, -26.6, s.ground(-11.2, -26.6)))
    eye = m + V((.4, 5.0, 1.30))
    on = Place(eye, m)
    p.eye(s, eye, on(.0, 0, 1.16), 54)
    lit(s, "Fen", 62, 24, 1.)

    def row(gap):
        out = []
        for i, (who, clip, size) in enumerate((("Miller", "Miller_Rest", 1.06), ("Baker", "Baker_Give", 1.10), ("Kid", "", 1.), ("Miller", "Miller_Rest", 1.10), ("Baker", "Baker_Give", 1.05))):
            u = -2.12 + 1.06 * i
            if who == "Kid":
                if gap:
                    continue
                f = small(s, 2, on(u, .55), 1.15, "a272f2")
            else:
                f = s.cast(who, ghost="a272f2").clip(clip, share=0).at(*on(u, .55), size=size)
            f.look(on(u + 10, .55 - 4.5))
            if who == "Miller":                             # his arms are crossed: down with them
                for q, k in (("_r", 1), ("_l", -1)):
                    f.reach(q, (.27 * k, -.16 * k, .80), (.6 * k, -.5, -1), own=True)
                f.bow(16)
            strides(f).nod(5)
            out.append(hair(s, f, "7446d6") if who == "Kid" else f)
        return out
    p.back([], come=(0, 0, 1.05))
    first = row(False)
    a = finish(s.shoot(p.w, p.h), **p.finely(dict(bg="000000", brush=3.2, outer=1.1, inner=.6, far=45, haze=s.haze)))
    walls = [o for o in s.land if not o.hide_render and o.type == "MESH"]

    def with_them(people, colour=1.):
        q = finish(s.shoot(p.w, p.h, only=people, holdout=walls), **p.finely(dict(outer=1.5, inner=.7)))
        return np.dstack([VIOLET(q[..., :3]), q[..., 3] * .92])
    p.layers.clear()
    away(first)
    p.back(first, come=(0, 0, 1.05))
    bare_land = p.layers[-1]["a"]
    for o in (o for f in first for o in f.objects):
        o.hide_render = False
    p.painting(with_them(first), come=(-.030, 0, 1.05))
    away(first)
    rest = row(True)
    p.painting(ink.over(bare_land, with_them(rest)), come=(-.012, 0, 1.05), when=(.34, .44))

    def she(ghost):
        at = on(-.03, -1.55)
        f = small(s, 2, at, 1.16, "b48cff" if ghost else None).look(eye).nod(-14)
        return wide_awake(s, hair(s, f, "8a5ae6" if ghost else None))
    kid = she(True)
    p.people([kid], lambda q: ink.grade(q, expose=1.0, sat=1.05, tint="dcc4ff"), come=(0, 0, 1.06), when=(.40, .50))
    p.glow("e4ccff", (kid.spot("chest"), .22, .28), when=(.42, .55))
    away([kid])
    kid = she(False)
    p.people([kid], come=(0, 0, 1.06), when=(.62, .84), alpha=(.72, .72))
    p.glow(GOLD, (kid.spot("chest") - V((0, 0, .10)), .055, .55), when=(.60, .80))
    p.drift("mote", 34, "ffe08a", .005, 17, add=True)


# ---- the lands, without whoever waits there ---------------------------------------------------------------------------------
def deep_light(p, s, at, wide, flat, colour, strength, when=None, alpha=(1, 1)):
    """Something shines under the water: a light lying flat on its surface, broken into ripples."""
    u, v = p.on(at)
    y, x = np.mgrid[0:p.h, 0:p.w].astype(F)
    x, y = (x / p.w - u) / wide, (y / p.h - v) * p.h / p.w / (wide * flat)
    x = x + .10 * np.sin(y * 9 + 1.3 * np.sin(y * 4)) * (.4 + abs(y))
    d = x * x + y * y
    a = np.exp(-d * 1.6) * .75 + np.exp(-d * 9) * .5
    a = a * (.80 + .20 * np.sin(y * 21 + 2.2 * np.sin(x * 3)))
    c = ink.rgb(colour) + (1 - ink.rgb(colour)) * np.exp(-d * 14)[..., None] * .7
    p.painting(np.dstack([c, np.clip(a * strength, 0, 1)]).astype(F), add=True, when=when, alpha=alpha)
    return p


@scene("Fenlight", "land", "Fen")
def the_town(p, s):
    """The town in the lake at dusk; and out on the open water something gives light from below."""
    p.eye(s, (12, 16, 11), (-8, -62, 4.5), 56)
    lit(s, "Fen", 62, 24, 1.05)
    p.back()
    p.glow("ffc070", ((-10, -60, 5), .32, .28))
    at = V((-3.5, -21.0, 0))
    deep_light(p, s, at, .13, .34, "ffd27a", .85, alpha=(.25, 1))
    you = from_behind(p, s, ((.88, .56), (.77, .64)), point=at)
    grip_strip(s, you[0])
    p.people(you, land=False, come=(.02, -.02, 1.04))
    p.drift("mote", 50, "ffe08a", .005, 4, add=True)


BOOK["Fenlight", "friend"] = BOOK["Fenlight", "waits"]      # at home, before the only place without a lamp


# ---- the heron's: the way home ----------------------------------------------------------------------------------------------
def boy_king(s):
    """The king before he was one: small, with a large head, and a crown that is too big for him."""
    k, c = king(s, age=1)
    k.boy = 1.62

    def wear():
        k.rig.pose.bones["head"].scale = (k.boy,) * 3
        bpy.context.view_layer.update()
        put_on(k, c, 1.30)
        c.root.matrix_world = c.root.matrix_world @ Matrix.Rotation(np.radians(7), 4, "Y")
        bpy.context.view_layer.update()
    return k, c, wear


def tip_of(f, bone):
    return f.rig.matrix_world @ f.rig.pose.bones[bone].tail


@scene("FenFerry", "king", "Fen")
def the_way_home(p, s):
    """A lost boy with a crown too large, at night in the marsh. The heron comes with a light in its bill, and he goes home on its tail."""
    m = V((-2.6, -62.6, 0))
    eye = m + V((-6.4, .6, 1.5))
    on = Place(eye, m)
    p.eye(s, eye, on(.62, 0, 1.50), 57)
    lit(s, "Fen", 62, 20, .30, .55)
    k, c, wear = boy_king(s)
    # Alone, in the dark.
    k.clip("Idle").at(*on(-.20, .3, -.04), size=.64).look(on(-.9, -6)).bow(6).nod(2, 8)
    for q, u in (("_r", 1), ("_l", -1)):
        k.reach(q, (-.10 * u, .26, 1.22 + .05 * u), (.8 * u, .1, -1), own=True).palm(q, (-u, .1, .25), (0, -1, 0)).fingers(q, .3)
    wear()
    p.painting(moment(p, s, [], [k], land=lambda q: ink.grade(remembered_as(q), expose=.70), gold=[c], again=lambda q: ink.grade(q, expose=1.15, sat=.6, tint="c8b0ff")), come=(0, 0, 1.05))
    # And then somebody comes.
    h = bare(s.cast("Heron").clip("Walk", share=.2), "crown").at(*on(1.22, .55, -.10), size=.40).look(on(30, -5))
    k.clip("Walk", share=.25).at(*on(-.20, .3, -.04), size=.64).look(on(30, -16)).nod(-12, 4)
    tail = tip_of(h, "tail")
    k.reach("_l", tail - on.r * .06 - V((0, 0, .04)), (-.5, -.3, -1)).fingers("_l", .7)
    wear()
    lamp = tip_of(h, "bill") - V((0, 0, .42))
    s.lamp(lamp - on.d * .3, "ffc070", 90, .15)
    s.lamp(on(.1, -1.0, 1.9), "ffc070", 60, .3, shadow=False)
    light = [stick(s, [lamp + V((0, 0, .42)), lamp + V((0, 0, .10))], .010, "3a2a4c"), ball(s, lamp, (.13, .13, .15), "ffe08a", glow=2.)]
    p.painting(moment(p, s, [], [h, k], gold=[c, *light], again=THEM), come=(0, 0, 1.05), when=(.30, .46))
    p.glow("ffc060", (lamp, .16, .8), (lamp, .05, .8), alpha=(.6, 1), when=(.30, .46))
    deep_light(p, s, V((lamp.x, lamp.y, 0)), .10, .30, "ffb850", .6, when=(.34, .5))
    p.glow("ffb850", *((q, .020, .8) for q in ((.806, .468), (.772, .410), (.840, .228), (.073, .440), (.351, .435), (.472, .427))), when=(.55, .75))
    token(p, s, 7, (.075, .80), .20), veil(p, 24)


# ---- the ferry warden's: no boats -------------------------------------------------------------------------------------------
def boat(s, at, along, length=3.4, wide=1.05, high=.46, colour="8a5a44", inside="5c3a34"):
    """A small open boat on the water. -> its parts"""
    at, a = V(at), V(along).normalized()
    b, up = V((-a.y, a.x, 0)), V((0, 0, 1))
    n, rim, keel, floor = 11, [], [], []
    for i in range(n):
        t = i / (n - 1) * 2 - 1
        w = wide / 2 * (1 - abs(t) ** 2.4)
        lift = high * (1 + .55 * abs(t) ** 3)
        rim.append((at + a * t * length / 2 - b * (w + .02) + up * lift, at + a * t * length / 2 + b * (w + .02) + up * lift))
        keel.append((at + a * t * length / 2 * .84 - b * w * .62 - up * .10, at + a * t * length / 2 * .84 + b * w * .62 - up * .10))
        floor.append((at + a * t * length / 2 * .92 - b * w * .70 + up * .16, at + a * t * length / 2 * .92 + b * w * .70 + up * .16))
    parts = []
    for i in range(n - 1):
        for k in (0, 1):
            parts.append(sheet(s, "Hull", colour, [rim[i][k], rim[i + 1][k], keel[i + 1][k], keel[i][k]]))
        parts.append(sheet(s, "Floor", inside, [floor[i][0], floor[i + 1][0], floor[i + 1][1], floor[i][1]]))
    return parts + [stick(s, [q[k] for q in rim], .035, "a8745a") for k in (0, 1)]


@scene("LostValley", "king", "Ferry")
def no_boats(p, s):
    """She asks for boats for those who wave on the far bank. He turns his back. So she takes her oar and goes alone."""
    m = V((27.2, .8, s.ground(27.2, .8)))
    eye = m + V((.3, -5.6, 1.75))
    on = Place(eye, m)
    p.eye(s, eye, on(0, 0, 1.30), 60)
    lit(s, "Ferry", 62, 24, .8)
    k, c = king(s, age=5)
    k.at(*on(1.80, .1)).look(on(9, -3.2)).nod(8, 0)
    put_on(k, c)

    s.without("FF_Plants", "FF_Stone")                      # what has grown there since
    # The water stands higher than in the game, up to the landing, so that a boat on it can be seen.
    shore = [on(u, 2.55 + .16 * np.sin(u * 1.7) + .10 * np.sin(u * 4.1 + 1), .10) for u in np.linspace(-9, 9, 46)]
    lake = [sheet(s, "Lake", "8f98d8", [*shore, on(260, 400, .10), on(-260, 400, .10)])]
    # The far bank: thorns, and somebody waves.
    far = [ball(s, on(-4.6, 10.5, -.35), (4.6, 1.6, 1.15), "4a3a78", detail=3, rough=.03, seed=2)]
    far += thorns(s, [on(-8.4, 11.6, .2), on(-7.6, 11.4, 2.6), on(-5.6, 11.5, 3.3), on(-3.4, 11.4, 2.5), on(-1.6, 11.5, 3.0), on(-.6, 11.6, .3)], .26, 81)
    them = []
    for i, (who, u, size, up) in enumerate((("Porter", -6.1, 1.0, 1), ("Customer", -5.0, .98, 2), ("Kid", -4.15, 1.05, 1), ("Salter", -3.2, 1.0, 2))):
        at = on(u, 9.6 + .2 * (i % 2), .52)
        f = small(s, 1, at, 1.25) if who == "Kid" else s.cast(who).at(*at, size=size)
        f.look(eye)
        for q, a in (("_r", 1), ("_l", -1)):
            if up == 2 or a > 0:
                f.reach(q, (.34 * a, .10, 2.02), (a, -.2, .2), own=True).fingers(q, .05)
            else:
                f.reach(q, (.26 * a, .12, .86), (a, -.4, -1), own=True)
        them.append(hair(s, f) if who == "Kid" else f)
    s.lamp(on(-4.4, 8.4, 2.6), "ffc070", 160, .3, shadow=False)

    w = s.cast("Ferrywoman").clip("Guard", share=.2).hide("FW_Yoke", "FW_Oar").at(*on(-.45, .3)).look(on(.6, -9))
    bend(w, "Head", (0, 0, 1), 52)
    arm(w, "_l", w.spot("Upper_l") + on.way(1, -.35, -.18) * .62, (-.5, -.3, -1), on.way(1, -.3, .32))
    arm(w, "_r", w.spot("Upper_r") + on.way(-1, .15, .16) * .70, (.4, -.4, -1), on.way(-1, .2, .10))
    opened_hand(opened_hand(w, "_l"), "_r")
    p.painting(moment(p, s, lake, [k, w], gold=[c], small=[*far, *them], edge=0), come=(0, 0, 1.05))
    away([w])

    hull = boat(s, on(-.62, 4.4, .02), on.way(-1, .30), 3.6, 1.15)
    w = s.cast("Ferrywoman").clip("Steer", share=.5).hide("FW_Yoke").at(*on(-.28, 4.50, .32)).look(on(-9, 4.5))
    p.painting(moment(p, s, lake, [k, *hull, w], gold=[c], small=[*far, *them], edge=0), come=(0, 0, 1.05), when=(.48, .60))
    p.glow("ffc060", (on(-4.4, 9.4, 1.9), .10, .40), alpha=(.5, 1))
    clasp(p, s, 12, (.065, .84), .17), veil(p, 25, .11)


# ---- what an echo is: the swing ----------------------------------------------------------------------------------------------
def swing_at(s, top, ahead, angle, long=2.35, wide=.54):
    """The seat on its two ropes, so many degrees out along `ahead`. -> its parts, the middle of the seat, which way the ropes run, where the hands hold them"""
    a, up, side = np.radians(angle), V((0, 0, 1)), V((ahead.y, -ahead.x, 0))
    way = ahead * np.sin(a) - up * np.cos(a)
    seat, flat = top + way * long, ahead * np.cos(a) + up * np.sin(a)
    parts = [stick(s, [top + side * k, seat + side * k], .017, "e6d6b0") for k in (wide / 2, -wide / 2)]
    c = [seat + flat * u + side * v for u, v in ((-.15, -.32), (.15, -.32), (.15, .32), (-.15, .32))]
    parts += [stick(s, [(c[0] + c[1]) / 2, (c[2] + c[3]) / 2], .035, "a8704c"), sheet(s, "Seat", "c48a5e", c), sheet(s, "Seat", "9a6444", [q + way * .05 for q in c])]
    return parts, seat, way, [seat - way * .52 + side * k for k in (wide / 2, -wide / 2)]


def sits(s, f, seat, ahead, angle, hands):
    """A child on the swing: thighs forward, both hands at the ropes, leaning back as far as it is up."""
    yaw, size = np.degrees(np.arctan2(-ahead.x, ahead.y)), f.root.matrix_world.to_scale().x
    f.at(0, 0, 0, yaw=yaw, size=size, tip=angle * .8)
    for q in ("_r", "_l"):
        f.turn("thigh" + q, (1, 0, 0), 84).turn("calf" + q, (1, 0, 0), -58 + angle)
    f.at(*(V(seat) - f.spot("pelvis") + V((0, 0, .07))), yaw=yaw, size=size, tip=angle * .8)
    for q, h in zip(("_r", "_l"), hands):
        f.reach(q, h, (.8 if q == "_r" else -.8, -.4, -.6)).fingers(q, .9)
    return f


@scene("LostValley", "echo", "Valley")
def the_swing(p, s):
    """A mother who is only remembered still pushes the swing, and nobody is on it. Then a living child climbs on, and she carries it high."""
    m = V((.2, -163.2, s.ground(.2, -163.2)))
    eye = m + V((.74, 6.28, 1.25))
    on = Place(eye, m)
    p.eye(s, eye, on(.15, 0, 1.55), 50)
    lit(s, "Valley", 55, 34, 1.05)
    pink = ("d9a6d6", "f0d6ea", "b98ac8", "e6bce0", "c79ad4")
    top, ahead = on(-.25, .45, 3.02), on.way(.76, -.65)
    wood = [stick(s, [on(-2.15, 1.0, -.1), on(-2.05, .95, 1.4), on(-1.75, .7, 2.7), on(-1.55, .6, 4.2)], .25, "6b4a3e", r1=.12), stick(s, [on(-1.95, .85, 2.3), on(-1.1, .45, 2.95), top + on.r * .1 + V((0, 0, .06)), on(1.35, .15, 3.30)], .12, "6b4a3e", r1=.04)]
    for i, (u, d, h, r) in enumerate(((-2.6, .9, 3.7, .75), (-1.5, .7, 4.1, .95), (-.5, .7, 3.95, .70), (.9, .3, 3.72, .52), (1.6, .2, 3.45, .42), (-3.3, .9, 3.2, .55))):
        wood.append(ball(s, on(u, d, h), (r, r * .8, r * .62), pink[i % 5], rough=.10, seed=i + 3))
    own = lambda q: q
    for i, angle in enumerate((8, 12, 50)):
        parts, seat, way, hands = swing_at(s, top, ahead, angle)
        foot = top - ahead * .78
        mum = s.cast("Baker", ghost="a272f2").hide("Baker_Light").clip("Baker_Give", share=0).at(foot.x, foot.y, m.z, size=1.10)
        mum.look(foot + ahead * 5).bow(6 if i < 2 else 12)
        for q, k in (("_r", 1), ("_l", -1)):
            if i < 2:                                       # her hands at the seat, or at the child's back
                mum.reach(q, hands[0 if k > 0 else 1] - ahead * .16 - V((0, 0, .22)), (.6 * k, -.4, -1)).palm(q, (0, .6, .8), (0, 1, -.1)).fingers(q, .05)
            else:
                mum.reach(q, (.20 * k, .58, 1.20), (.6 * k, -.4, -1), own=True).palm(q, (0, .7, .7), (0, .7, -.7)).fingers(q, .05)
        who = []
        if i:
            kid = sits(s, small(s, 4, on(0, 0), 1.25), seat, ahead, angle, hands)
            who = [face_of(s, hair(s, kid), "glad" if i == 1 else "laugh")]
        p.painting(moment(p, s, [], [*wood, *parts, *who], land=own, again=own, echoes=[mum]), come=(0, 0, 1.05), when=None if i == 0 else ((.30, .38), (.58, .66))[i - 1])
        if i == 0:
            p.glow("c79bff", (mum.spot("chest"), .16, .30), alpha=(.3, 1))
        away([mum, *parts, *who])
    p.drift("petal", 30, "ffd6ee", .010, 4, come=(.05, -.05, 1.12))


# ---- the hounds': they were his ----------------------------------------------------------------------------------------------
def block(s, at, a, b, size, colour):
    """A box: at is the middle of its underside, a and b its level axes, size along a, b and upwards."""
    at, up = V(at), V((0, 0, 1))
    c = lambda u, v, w: at + a * size[0] * u / 2 + b * size[1] * v / 2 + up * size[2] * w
    faces = [[(-1, -1, 1), (1, -1, 1), (1, 1, 1), (-1, 1, 1)]] + [[(*p, 0), (*q, 0), (*q, 1), (*p, 1)] for p, q in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1)))]
    return [sheet(s, "Block", colour, [c(*q) for q in f]) for f in faces]


def chair(s, at, ahead, wood="7a4a38", cloth="a8323e"):
    """A high chair with arms, seat at .52. ahead: where whoever sits in it looks."""
    at, a = V(at), V(ahead).normalized()
    b, up = V((a.y, -a.x, 0)), V((0, 0, 1))
    on = lambda u, v, h=0.: at + a * u + b * v + up * h
    out = [*block(s, on(0, 0, .36), a, b, (.66, .74, .10), wood), *block(s, on(0, 0, .46), a, b, (.58, .62, .06), cloth), *block(s, on(-.34, 0, .0), a, b, (.09, .78, 1.72), wood), *block(s, on(-.285, 0, .62), a, b, (.03, .58, .96), cloth)]
    for v in (-.37, .37):
        out += [*block(s, on(.28, v), a, b, (.09, .09, .74), wood), *block(s, on(-.02, v, .74), a, b, (.72, .11, .07), wood), ball(s, on(-.34, v, 1.79), .075, "d9a445")]
    return out


def rug(s, at, ahead, colour="7a3f72", edge="d9a445", wide=.62):
    """A rug over the knees of whoever sits at `at`: along the thighs, and down before the shins."""
    at, a, up = V(at), V(ahead).normalized(), V((0, 0, 1))
    b = V((a.y, -a.x, 0))
    line = [(.02, .84), (.20, .83), (.38, .81), (.52, .77), (.60, .66), (.64, .45), (.66, .16)]
    n, rows = 9, []
    for i, (u, h) in enumerate(line):
        row = []
        for j in range(n):
            v = (j / (n - 1) * 2 - 1)
            sag = .10 * max(0, abs(v) - .55) * (1 if i < 4 else 0) + .05 * (1 - abs(v)) * (1 if 0 < i < 4 else 0) * .6
            row.append(at + a * (u + .025 * np.sin(j * 2.1 + i) * (i > 3)) + b * v * wide / 2 * (1 + .04 * i) + up * (h - sag))
        rows.append(row)
    out = [sheet(s, "Rug", colour, [rows[i][j], rows[i][j + 1], rows[i + 1][j + 1], rows[i + 1][j]]) for i in range(len(line) - 1) for j in range(n - 1)]
    out += [sheet(s, "Rug", colour, [rows[i][j], rows[i + 1][j], rows[i + 1][j] - up * (.30 if i < 4 else .0), rows[i][j] - up * .30]) for i in range(4) for j in (0, n - 1)]
    return out + [stick(s, [q + a * .004 for q in rows[-1]], .022, edge)]


def brazier(s, at, on, seed=5):
    at, up = V(at), V((0, 0, 1))
    legs = [stick(s, [at + on.way(np.cos(a), np.sin(a)) * .34, at + on.way(np.cos(a), np.sin(a)) * .10 + up * .45, at + on.way(np.cos(a), np.sin(a)) * .36 + up * .74], .030, "4a4258") for a in (.4, 2.5, 4.6)]
    bowl = [stick(s, [at + up * .56, at + up * .78], .22, "5a5068", r1=.46), stick(s, [at + up * .76, at + up * .80], .48, "d9a445")]
    return [*legs, *bowl], flames(s, at + up * .74, on, .34, .50, seed, d=.10)


@scene("OldCapital", "king", "Room")
def they_leave(p, s):
    """The hounds were his, and lay at his feet by the fire. He looks at nobody any more; they get up and go to the one who stands in the door."""
    eye = V((-4.2, -2.9, 1.50))
    m = V((-1.35, -.45, 0))
    on = Place(eye, V((-.55, .15, 0)))
    on.m = m
    p.eye(s, eye, (2.6, 2.75, 1.20), 62)
    chamber(s, moon=1.9, fire=.0)
    s.without("Room_Table", "Room_Candles", "Room_Stands")
    face = on.way(-.62, -.78)                               # into the fire, away from the door
    seat = on(-.55, .55)
    throne = chair(s, seat, face)
    bowl, fire = brazier(s, on(-1.75, .25), on)
    s.lamp(on(-1.70, -.25, 1.25), "ffa040", 60, .2)
    k, c = king(s, age=5)
    yaw = np.degrees(np.arctan2(-face.x, face.y))
    k.at(0, 0, 0, yaw=yaw)
    for q, side in ((1, "_r"), (-1, "_l")):
        k.aim("thigh" + side, "calf" + side, (.16 * q, 1, .0)).aim("calf" + side, "foot" + side, (.02 * q, .10, -1)).aim("foot" + side, "ball" + side, (.12 * q, 1, -.45))
    k.at(*(seat + V((0, 0, .62)) - face * .06 - k.spot("pelvis")), yaw=yaw)
    k.bow(8).nod(14, 6)
    put_on(k, c)
    cover = rug(s, seat, face)
    by = V((face.y, -face.x, 0))                            # his right; the hand on that side is the one towards the door
    hand = seat - by * .60 + face * .12 + V((0, 0, .70))

    def lays(at, way):
        k.reach("_l", at, (-.9, -.3, .1)).palm("_l", way, V((0, 0, -1)) + by * .6, own=False).fingers("_l", .12)
    k.reach("_r", seat + by * .40 + face * .20 + V((0, 0, .84)), (.9, -.3, -.2)).palm("_r", face, V((0, 0, -1)), own=False).fingers("_r", .25)
    door = V((6.15, 3.5, 0))

    def room(a, b, *more):
        return moment(p, s, [*throne, *bowl], [k, *cover], gold=[c, *fire], small=more, pale=[a, b])
    # As it was.
    s.lamp(on(.8, -.8, 2.8), "b9a4ff", 120, .6, shadow=False)
    a = s.cast("Dawn").clip("RestA", share=.5).at(*(hand - by * .30 - face * .55), size=.62).look(hand + face * 6 - by * 1.2)
    head = next(n.name for n in a.rig.pose.bones if n.name.lower() == "head")
    move = hand + face * .10 - by * .06 - V((0, 0, .16)) - a.spot(head)     # her head under his hand
    a.root.matrix_world = Matrix.Translation(V((move.x, move.y, 0))) @ a.root.matrix_world
    bpy.context.view_layer.update()
    b = s.cast("Dusk").clip("Lie", share=1.).at(*on(1.85, 1.5), size=.62).look(on(-1.5, -1.2))
    lays(a.spot(head) - by * .05 - face * .06 + V((0, 0, .20)), face * .8 - by * .5 - V((0, 0, .25)))
    p.painting(room(a, b), come=(0, 0, 1.05))
    away([a, b])
    lays(hand, face * .45 - by * .35 - V((0, 0, 1)))
    # Then somebody stands in the door.
    s.lamp((5.6, 3.5, 2.2), "e8ccff", 120, .4, shadow=False)
    light = [sheet(s, "Outside", "ead0ff", [(6.95, 2.3, 0), (6.95, 4.7, 0), (6.95, 4.7, 3.6), (6.95, 2.3, 3.6)], glow=1.5), sheet(s, "Beam", "a884ea", [(6.3, 2.75, .012), (6.3, 4.25, .012), (1.9, 3.1, .012), (2.6, .9, .012)], glow=.8)]
    who = lost(s).at(6.45, 3.45, 0).look(eye)
    faced(s, who, "calm")
    a = s.cast("Dawn").clip("Walk", share=.2).at(*on(1.62, 1.1), size=.64).look(door)
    b = s.cast("Dusk").clip("Walk", share=.6).at(*on(1.56, 3.5), size=.64).look(door)
    p.painting(room(a, b, *light, who), come=(0, 0, 1.05), when=(.40, .54))
    p.glow("e4ccff", ((6.3, 3.5, 1.5), .13, .40), when=(.40, .56))
    p.glow("ffb050", (on(-1.75, .25, 1.0), .15, .45), alpha=(1, .5))
    p.drift("ember", 18, "ffb060", .007, 9, come=(-.01, -.05, 1.12), add=True)
    token(p, s, 8, (.075, .80), .20), veil(p, 26)


@scene("FenFerry", "land", "Ferry")
def the_ferry(p, s):
    """The one ferry on the evening marsh. Its lamp burns, and nobody is on it."""
    p.eye(s, game(-36, -22, 11.5), game(3, 3, 5.4), 72)
    lit(s, "Ferry", 62, 24, 1.05)
    p.back()
    p.glow("ffc070", (game(1.2, -1.3, 7.2), .17, .55), alpha=(.4, 1))
    you = from_behind(p, s, ((.14, .58), (.26, .66)), point=game(0, 0, 6))
    grip_strip(s, you[0])
    p.people(you, land=False, come=(-.02, -.02, 1.04))
    p.drift("mote", 50, "ffe08a", .005, 4, add=True)


# ---- the last map ----------------------------------------------------------------------------------------------------------
@scene("OldCapital", "map")
def the_whole_way(p, s):
    """The map as on every page (journey.the_map). By now so many roads lie behind you that their layers run out of letters, so all that is only light and never moves becomes one."""
    the_map("OldCapital")(p, s)
    out, same = [], ("come", "end", "alpha", "only", "dye", "needs", "lacks")
    for l in p.layers:
        b = out[-1] if out else None
        if b and b["add"] and l["add"] and not b["when"] and not l["when"] and b["a"].shape == l["a"].shape and all(b[k] == l[k] for k in same):
            much = b["a"][..., 3:] + l["a"][..., 3:]
            light = b["a"][..., :3] * b["a"][..., 3:] + l["a"][..., :3] * l["a"][..., 3:]
            much = np.maximum(much.clip(0, 1), light.max(axis=2, keepdims=True).clip(0, 1))
            b["a"] = np.dstack([(light / np.maximum(much, 1e-6)).clip(0, 1), much]).astype(F)
        else:
            out.append(l)
    p.layers[:] = out


# ==== N432: the comics between the stages as one story, three pages each (docs/design/story-between.md) =======================
for n_ in ("Baker", "Miller", "Washer", "Customer", "Fishmonger", "Salter", "Porter", "Sentry"):      # everybody can run as the guards do
    CAST["Run" + n_], CLIPS["Run" + n_] = CAST[n_], "Guard"


def runner(s, name, at, to, share=.3, size=1., clip="Sprint_Loop"):
    f = s.cast("Run" + name).clip(clip, share=share).hide("Prop", "Fish", f"{name}_Light")
    return f.at(*at, size=size).look(to)


# ---- the cablewright's: he cut it ------------------------------------------------------------------------------------------
def torn_bridge(s, far=-181.6, near=-141.):
    """The great bridge without its middle: between the two cuts nothing is left, the towers stand, and what carried it hangs down from them."""
    import bmesh
    old = bpy.data.objects["LS_Span"]
    s.without("LS_Span")
    o = s.link(old.copy())
    o.data, b = old.data.copy(), bmesh.new()
    b.from_mesh(o.data)
    b.verts.ensure_lookup_table()
    seen, gone = set(), []
    for v in b.verts:
        if v.index in seen:
            continue
        part, todo = [], [v]
        seen.add(v.index)
        while todo:
            q = todo.pop()
            part.append(q)
            for e in q.link_edges:
                w = e.other_vert(q)
                if w.index not in seen:
                    seen.add(w.index)
                    todo.append(w)
        at = [o.matrix_world @ q.co for q in part]
        y, high = sum(q.y for q in at) / len(at), max(q.z for q in at)
        if far < y < near or (-194.4 < y < -134.8 and high > 12.9):
            gone += part
    bmesh.ops.delete(b, geom=gone, context="VERTS")
    b.to_mesh(o.data)
    b.free()
    o.hide_render = False
    rng, out = np.random.default_rng(4), [o]
    for y, k in ((-194.3, 1), (-135.0, -1)):                # the cut cables along the towers, and a few loose ends at the deck
        for x in (-4.1, 4.1):
            out.append(stick(s, [(x, y, 31.5), (x, y + 2.2 * k, 24), (x, y + 2.9 * k, 16), (x, y + 3.4 * k, 8), (x, y + 2.6 * k, 1)], .17, "4a4460", r1=.07))
        end = far if k > 0 else near
        for x in (-3.6, -2.1, .4, 1.9, 3.5):
            a = rng.uniform(.5, 1.6)
            out.append(stick(s, [(x, end - .6 * k, 10.5), (x + .1, end + .5 * k, 10.3), (x + .2, end + .8 * k, 10.4 - a * 1.6)], .06, "4a4460", r1=.03))
            out.append(block(s, (x, end + .5 * k, 10.35 - .1 * a), V((1, 0, 0)), V((0, 1, .0)), (.7, 1.0 * a, .10), "7a5148")[0])
    return out


def low_sun(s, eye, at, r=30., low=27., far=480., colour="ffdfa8"):
    """A sun half gone down behind the sea. at: degrees from +y towards -x."""
    a, e = np.radians(at), V(eye)
    d, side = V((-np.sin(a), np.cos(a), 0)), V((np.cos(a), np.sin(a), 0))
    c = e + d * far
    return [sheet(s, "Sun", colour, [c + side * np.cos(w) * r + V((0, 0, np.sin(w) * r - low)) for w in np.linspace(0, np.pi, 33)], glow=1.6)], c - V((0, 0, low - r * .3))


@scene("Fenlight", "far", "Span")
def on_the_other_side(p, s):
    """The bridge is gone. On the other side, small, somebody with a kite still waits, and the sun is half down. It is the picture of the letter (Ashforge, `reads`)."""
    eye = V((28, -222, 17.5))
    p.eye(s, eye, (-10, -164.5, 14.2), 46)
    lit(s, "Span", 150, 16, .9)
    torn_bridge(s)
    sun, c = low_sun(s, eye, 30.2)
    at = V((1.6, -182.9, 10.95))
    a = lost(s).at(*at, size=1.45).look((5, -140, 0))
    a.reach("_r", a.spot("Head") + V((-.25, .35, .42)), (.6, -.3, -1)).fingers("_r", .9)
    hand = a.spot("hand_r")
    up = hand + V((-1.5, 1.6, 5.0))
    fly = [kite(s, up, 2.1, 0)[0], stick(s, [up + V((.1 * k, .24 * np.sin(k * 1.5) - .12 * k, -1.5 - .42 * k)) for k in range(8)], .11, "f0667c", r1=.06)]
    line = stick(s, [hand, hand.lerp(up, .5) - V((0, 0, .35)), up - V((.2, 0, .5))], .030, "fff0d0")
    s.sun(1.6, "ffd0a0", 205, 12)
    p.painting(moment(p, s, [], [], land=lambda q: ink.grade(remembered_as(q), expose=.95), gold=sun), come=(0, 0, 1.05))
    p.people([a], lambda q: ink.grade(q, expose=1.5, sat=.9, tint="eedcff"), come=(0, 0, 1.05), outer=.8, inner=.4)
    p.glow("ffcf8a", (c, .20, .55), (c, .07, .5), alpha=(1, .6))
    s.lamp(up + (eye - up).normalized() * 6, "ffffff", 900, .5, shadow=False)
    sway = dict(come=(-.006, -.008, 1.05), end=(.004, .006, 1.))
    p.people([fly[1], line], KITE, outer=.25, inner=0, **sway)
    p.people(fly[:1], KITE, outer=.9, inner=.5, **sway)
    p.drift("mote", 24, "f0d8ff", .004, 5, come=(.03, -.03, 1.12), add=True)
    clasp(p, s, 11, (.93, .86), .15), veil(p, 31, .11)


def flat_hand(f, side, degrees=-40):
    """The cablewright's glove opened flat."""
    a, b, c = (f.spot(n + side) for n in ("Hand", "Fingers", "Tips"))
    return swing(f, "Fingers" + side, Matrix.Rotation(np.radians(degrees), 3, (b - a).cross(c - b).normalized()))


def lids(s, f, shut=1.):
    """The cablewright with his eyes shut, or so far that he looks down. Call it when his head stands as it should. -> what has to be drawn with him"""
    low = .0125 * (shut * 2 - 1)
    m, out = f.matrix("Head"), []
    for k in (1, -1):
        y = lambda x, more: .1355 - .0135 * np.clip((x - .018) / .03, 0, 1.6) + more
        upper = [(x, .1478 + .0125 * np.sin(np.pi * t) ** .7) for t in np.linspace(0, 1, 9) for x in (.017 + .057 * t,)]
        lower = [(x, .1470 - low * np.sin(np.pi * t) ** .8) for t in np.linspace(0, 1, 9) for x in (.017 + .057 * t,)]
        out.append(sheet(s, "Lid", "a8684a", [m @ V((x * k, y(x, .006), z)) for x, z in upper + lower[::-1]]))
        out.append(stick(s, [m @ V((x * k, y(x, .008), z + .003)) for x, z in lower], .0022, "2a1a22"))
    return out


def living(s, k, at, to, hair_="33242a", mood="fear", size=1., **paint):
    """Somebody of the valley with a face, in the middle of a run. (The baker, the miller and the washerwoman have only light there: they are echoes.)"""
    f = one(s, hair=hair_, **{**{n: c for n, c in KIDS[k].items() if n != "hair"}, **paint})
    f.age = "boy"
    f.at(*at, size=size).look(to).bow(13)
    return f


@scene("Fenlight", "crowd", "Span")
def all_of_them_over(p, s):
    """The same bridge, full of people who run out of the valley. At its far end stands the lost one under his kite and waves the others past."""
    z = 10.72
    eye = V((-.6, -138.0, z + 1.42))
    p.eye(s, eye, (.35, -160, z + 2.55), 58)
    lit(s, "Span", 200, 26, .95)
    to = lambda x, more=0.: (x * .5 + 1.4 + more, -132, 0)
    a = lost(s).at(-2.15, -145.4, z + .38, size=1.08).look((-.6, -137, 0), 6)
    box = [stick(s, [(-2.15, -145.4, z - .05), (-2.15, -145.4, z + .38)], .40, "7a5a44")]
    a.bow(4).nod(0, -8)
    a.reach("_l", a.spot("Head") + V((-.36, .12, .34)), (-1, -.3, -.4)).fingers("_l", .9)
    a.reach("_r", a.spot("upperarm_r") + V((.52, .22, .10)), (.3, -.3, -1)).palm("_r", (1, .45, .12), (0, .3, 1), own=False)
    faced(s, a, "calm")
    hand = a.spot("hand_l")
    up = hand + V((.55, -.8, .98))
    fly = [kite(s, up, .72, 0)[0], stick(s, [up + V((.05 * q + .05 * np.sin(q * 1.4), .1, -.54 - .045 * q)) for q in range(9)], .030, "f0667c", r1=.018)]
    line = stick(s, [hand, hand.lerp(up, .5) - V((.05, 0, .05)), up - V((0, 0, .2))], .008, "fff0d0")
    porter = runner(s, "Porter", (.06, -142.5, z), to(.6), .36)
    near = [porter, runner(s, "Customer", (1.95, -144.3, z), to(2.6), .87)]
    kid = small(s, 0, (.86, -142.1, z), 1.10).look(to(1.4))        # a child by the carrier's hand
    strides(kid.bow(10))
    kid.reach("_r", porter.spot("hand_l") + V((.02, .06, -.03)), (-.6, -.2, -.5))
    hair(s, kid), faced(s, kid, "fear")
    people = []
    for k, x, y, h, size in ((1, -.75, -146.0, "2b2228", 1.05), (3, .85, -146.4, "8f3f22", 1.0), (4, 2.9, -147.0, "4a3428", 1.02)):
        f = strides(living(s, k, (x, y, z), to(x), h, size=size), 26 if k % 2 else -26, 28 if k % 2 else -28)
        people.append(faced(s, f, "fear"))
    far = [runner(s, n, (x, y, z), to(x), t) for n, x, y, t in (("Salter", 2.2, -149.3, .2), ("Fishmonger", .5, -149.0, .72), ("Miller", -.9, -150.5, .5), ("Washer", 1.3, -152.6, .3), ("Baker", -.5, -155.2, .9), ("Customer", 2.6, -154.5, .05), ("Porter", .7, -158.5, .6), ("Miller", 2., -160.5, .1))]
    p.painting(moment(p, s, box, [*near, kid, *people], small=far, again=lambda q: ink.grade(q, expose=1.25, sat=.60, tint="dcc4ff")), come=(0, 0, 1.05))
    p.people([a], lambda q: ink.grade(q, expose=1.35, sat=.95, tint="eedcff"), come=(0, 0, 1.05), outer=1.6, inner=.8)
    p.people([fly[1], line], KITE, outer=.7, inner=0, come=(-.004, -.006, 1.05))
    p.people(fly[:1], KITE, outer=1.5, inner=.8, come=(-.004, -.006, 1.05))
    p.drift("mote", 20, "f0d8ff", .004, 5, come=(.03, -.03, 1.12), add=True)
    veil(p, 32, .11)


@scene("Fenlight", "cuts", "Span")
def eyes_shut(p, s):
    """Behind him the king lets the flag fall. The cablewright shuts his eyes and cuts."""
    m = V((0, -122.6, s.ground(0, -122.6)))
    eye = m + V((.15, 2.45, 1.66))
    on = Place(eye, m)
    s.without("Cable")
    p.eye(s, eye, on(-.06, 0, 1.55), 52)
    lit(s, "Span", 48, 30, .95)
    k, c = king(s, age=5)
    k.at(*on(-1.38, 2.4, .25)).look(on(-.5, -3))
    put_on(k, c)
    stand_ = platform(s, on(-1.38, 2.4))
    w = wright(s, "LetGo", 60).at(*on(.36, .30, 0)).look(on(-.35, -3))
    bend(bend(w, "Torso", (1, 0, 0), -8), "Head", (1, 0, 0), -7)
    at = on(-.10, -.10, 1.20)
    down = on.way(-.25, -.05, -.95)
    stance = {n: b.matrix_basis.copy() for n, b in k.rig.pose.bones.items()}
    for step, (pole, t) in enumerate((((.74, 0, .44), 0.), ((1., -.1, -.50), 1.))):
        for n, b in k.rig.pose.bones.items():
            b.matrix_basis = stance[n]
        bpy.context.view_layer.update()
        d = on.way(*pole)
        grip = k.spot("upperarm_l") + d * .50 + on.d * -.14
        k.reach("_l", grip, (.5, -.4, -.6)).palm("_l", d, -on.d, own=False).fingers("_l", 1.)
        staff_ = [stick(s, [grip - d * .25, grip + d * 1.05], .022, "5a3a34")]
        side = on.way(-.3, 0, -1) if step else on.way(1, 0, -.1)
        far_ = lambda q, h: grip + d * q + side * h + on.d * .05 * np.sin(q * 9)
        staff_.append(sheet(s, "Flag", "ffd27a", [far_(1.03, 0), far_(.98, .20), far_(1.03, .40), far_(.95, .60), far_(.76, .50), far_(.52, .58), far_(.50, .30), far_(.52, 0)]))
        hold = at + on.r * .13 - down * .10 - down * .17 * (1 - t)
        arm(w, "_r", hold - on.d * .02, (-.8, -.4, -.6), on.way(-.6, -.2, -.6))
        arm(w, "_l", at + on.r * .42 + V((0, .0, .03)), (.7, -.4, -.8), on.way(-.6, -.5, -.3))
        q = lambda a, b: hold + down * a + on.r * b - on.d * .06
        knife = [stick(s, [hold - down * .10, hold + down * .09], .026, "5a3a34"), sheet(s, "Knife", "f2f5ff", [q(.08, -.03), q(.08, .04), q(.34, .05), q(.46, -.01), q(.34, -.06), q(.16, -.055)])]
        if step:
            left = rope(s, [at + on.r * -.16 + V((0, 0, -.16)), on(-.42, -.1, 1.10), on(-.9, -.06, 1.24), on(-3., .1, 1.9)], .052, "c3c7dc")
            right = rope(s, [at + on.r * .16 + V((0, 0, .02)), on(.36, -.1, 1.20), on(.9, -.06, 1.26), on(3., .1, 1.8)], .052, "c3c7dc")
            line = [*left, *right] + [stick(s, [at + on.r * (.17 * v) + V((0, 0, -.15 if v < 0 else .02)), at + on.r * (.17 * v - .09 * v) + on.way(-.2 * v, -.4, e) * .13], .011, "c3c7dc", r1=.004) for v in (-1, 1) for e in (-.9, -.2, .5, 1.)]
        else:
            line = rope(s, [on(-3., .1, 1.52), on(-1., -.06, 1.27), at, on(1., -.06, 1.27), on(3., .1, 1.52)], .052, "c3c7dc")
        shut = lids(s, w) if step else []
        p.painting(moment(p, s, [*line, *stand_], [w, *shut, *knife, k], gold=[c, *staff_], land=lambda q: ink.grade(remembered_as(q), expose=.85)), come=(0, 0, 1.05), when=(.34, .42) if step else None)
        away([*line, *knife, *staff_, *shut])
    p.glow("fff6e0", (at, .05, .9), when=(.34, .40), alpha=(1, 0))
    veil(p, 33, .11)


# ---- the pangolin's: what the swords were for, and who took the second one ---------------------------------------------------
def sentry(s, at, to, share=.3):
    """One who kept the valley's gate shut: blue coat, iron hat."""
    return s.cast("RunSentry").clip("Guard_Idle", share=share).hide("Spear").at(*at).look(to)


@scene("LastSpan", "swords", "Forge")
def the_last_two(p, s):
    """The swords are ready, one for everybody who is to keep the valley's gate shut. The last two are yours."""
    m = V((-6.4, -46.6, s.ground(-6.4, -46.6)))
    eye = V((-1.9, -43.5, m.z + 1.50))
    on = Place(eye, m)
    p.eye(s, eye, on(-.05, 0, 1.22), 58)
    lit(s, "Forge", 50, 24, .65)
    s.lamp(on(-.2, -1.8, 2.2), "ffd2a0", 70, .4)
    troop, steel = [], []
    for i, (u, d, t) in enumerate(((-1.30, .15, .2), (-1.95, .70, .5), (-2.55, 1.35, .8))):
        g = sentry(s, on(u, d), on(u + 1.2, -4), t)
        blade, parts = new_sword(s)
        wield(g, blade, g.spot("spine_02") + on.way(.10, -1) * .36 - V((0, 0, .06)), (0, 0, 1), flat=-on.d, hands="rl")
        troop.append(g), steel.extend(parts)
    k, c = king(s, age=4)
    k.at(*on(-.30, .35)).look(on(2.6, -1.3)).bow(7).nod(5)
    blade, offered = new_sword(s)
    at = on(.02, -.34, 1.13)
    wield(k, blade, at, on.way(1, -.10, .06), flat=V((0, 0, 1)) - on.d * .35, hands="r")
    k.reach("_l", at + on.way(1, -.10, .06) * .46 - V((0, 0, .05)), (-.3, -.3, -1)).palm("_l", on.way(.3, -1), (0, 0, 1), own=False).fingers("_l", .1)
    put_on(k, c)
    b = unmasked(s, True, "glad").clip("Guard_Idle", share=.6).at(*on(1.22, .10)).look(on(-1.4, -1.5)).nod(8)
    for side, far in (("_r", .88), ("_l", .66)):
        b.reach(side, at + on.way(1, -.10, .06) * far - V((0, 0, .06)) - on.d * (.10 if side == "_l" else -.02), (.3 if side == "_r" else -.3, -.3, -1)).palm(side, on.way(-1, .2), (0, 0, 1), own=False).fingers(side, .15)
    a = unmasked(s, False, "glad").clip("Guard_Idle", share=.2).at(*on(2.02, .30)).look(on(.4, -3.4)).nod(-4)
    own, mine = new_sword(s)
    wield(a, own, a.spot("spine_02") + on.way(-.10, -1) * .34 + V((0, 0, .02)), on.way(.36, 0, 1), flat=-on.d, hands="r")
    p.painting(moment(p, s, [], [*troop, *steel, k, *offered, b, a, *mine], gold=[c], again=THEM), come=(0, 0, 1.05))
    p.people([a, b], lambda q: ink.grade(q, expose=1.18, sat=.85, tint="e6d2ff"), come=(-.012, 0, 1.05))
    p.people([*offered, *mine], lambda q: ink.grade(q, expose=1.2, sat=1.2, tint="fff0d0"), come=(-.012, 0, 1.05))
    p.glow(GOLD, (at + on.r * .6, .16, .35), alpha=(.2, 1))
    p.drift("ember", 22, "ffb060", .007, 9, come=(.02, -.05, 1.12), add=True)
    token(p, s, 6, (.125, .80), .16), veil(p, 34)


@scene("LastSpan", "taken", "Room")
def one_of_the_two(p, s):
    """By night, while you two sleep, a dark hood with a small lamp on its breast takes one of the two swords."""
    p.eye(s, (.35, -3.3, 1.78), (.35, 3.0, 1.10), 68)
    chamber(s, moon=1.1, fire=.0)
    s.without("Room_Table", "Room_Candles", "Room_Stands")
    s.look = MOON
    s.lamp((-1.8, .2, 2.6), "9fb4ff", 130, .4)
    s.lamp((1.6, 1.0, 2.7), "b9c4ff", 150, .4)
    x, y = 1.25, 2.0
    rack = [stick(s, [V((x - .62, y + .10, h)), V((x + .62, y + .10, h))], .045, "6b4a3a") for h in (.52, 1.12)]
    rack += [stick(s, [V((x + k, y + .12, 0)), V((x + k, y + .12, 1.28))], .055, "7a5744") for k in (-.62, .62)]
    (stay, still), (goes, taken) = new_sword(s), new_sword(s)
    turned(stay, (x - .28, y, 1.34), (.02, .05, -1), (0, -1, 0)), turned(goes, (x + .28, y, 1.34), (-.02, .05, -1), (0, -1, 0))
    beds, sleep = [], []
    for i, (bx, by) in enumerate(((-1.15, 1.35), (-1.45, 2.75))):
        beds += [*block(s, (bx, by, .24), V((1, 0, 0)), V((0, 1, 0)), (2.1, .86, .34), "5a4a70"), stick(s, [V((bx - 1.02, by - .40, .45)), V((bx + 1.02, by - .40, .45))], .05, "7a5744"),
                 ball(s, (bx + .72, by, .58), (.25, .32, .09), "cfc6ea")]
        sleep.append(unmasked(s, bool(i), "asleep", hood=False).clip("Guard_Idle").at(bx - .92, by, .70, yaw=90, tip=86))
    dark = lambda q: ink.grade(remembered_as(q), expose=.92)
    soft = lambda q: ink.grade(q, expose=1.45, sat=.80, tint="d4c4ff")
    p.painting(moment(p, s, [*rack, *beds], [*sleep, *still, *taken], land=dark, again=soft), come=(0, 0, 1.05))
    h = hood(s).at(x + .95, 1.55, 0).look((x - 1.2, .2, 0)).bow(5)
    grip = V((x + .46, 1.34, 1.40))
    way = V((-.34, -.10, -1))
    turned(goes, grip, way, front=(0, -1, 0))
    hold = grip - way.normalized() * .09
    h.reach("_r", hold + V((.06, .02, .0)), (.3, -.6, -1)).fingers("_r", .95).palm("_r", (-.9, -.2, .05), (0, 1, 0), own=False)
    p.painting(moment(p, s, [*rack, *beds], [*sleep, *still, *taken, h], land=dark, again=soft), come=(0, 0, 1.05), when=(.30, .44))
    p.glow("ffcf70", (h.spot("heart"), .03, .9), (h.spot("heart"), .11, .45), when=(.34, .5))
    token(p, s, 6, (.045, .80), .20), veil(p, 6, .09)


# ---- the heron's: a light for everybody, and for one of them none -------------------------------------------------------------
def tail_on(s, at, long=.26, wide=.034):
    """A strip of the kite's tail knotted to a hook. at: the hook's end."""
    at = V(at)
    out = [stick(s, [at + V((0, .05, .05)), at + V((0, .01, .05)), at + V((0, -.015, .02)), at], .009, "d9a445"), stick(s, [at + V((-.02, -.012, -.004)), at + V((.02, -.014, .004))], .019, TAIL, r1=.016)]
    for k, l in ((-1, 1.), (1, .78)):
        line = [at + V((k * (.012 + .050 * t ** .8 + .012 * np.sin(5 * t)), -.014 - .004 * k, -long * l * t)) for t in np.linspace(0, 1, 12)]
        out.append(ribbon(s, line, wide, V((1, 0, .25 * k))))
    return out


def tongue(s, at, on, size=.10):
    """One small flame. on: how the camera stands (Place)."""
    shape = ((0, 0), (.30, .16), (.34, .42), (.16, .72), (.03, 1.12), (-.10, .74), (-.30, .46), (-.28, .16))
    return [sheet(s, "Fire", c, [V(at) + on.r * u * size * k + V((0, 0, v * size * k * 1.15)) - on.d * .006 * i for u, v in shape], glow=g) for i, (c, k, g) in enumerate((("ff8a2c", 1., 1.3), ("ffd070", .66, 1.7), ("fff8dc", .36, 2.)))]


def lamp_hall(s, x0, step, half, z0, high, rows, gap, size=1.):
    """His wall of lamps, one for everybody who was lost; the gap-th (place from the middle, row) is not there. -> wall, lamps, (place, row, its light), the empty place"""
    far = abs(x0) + step * (half + 2)
    wall, lamps, spots, empty = [sheet(s, "Wall", "3a2c66", [(-far, 1.3, -1), (far, 1.3, -1), (far, 1.3, 6), (-far, 1.3, 6)])], [], [], None
    for j in range(rows):
        z = z0 + high * j
        wall += [stick(s, [V((-far, 1.02, z)), V((far, 1.02, z))], .030, "6b4f7c"), sheet(s, "Board", "54407a", [(-far, .92, z + .03), (far, .92, z + .03), (far, 1.28, z + .035), (-far, 1.28, z + .035)])]
        for i in range(-half, half + 1):
            at, up = V((x0 + step * i, 1.02, z + .04)), lambda h: V((0, 0, h * size))
            if (i, j) == gap:
                empty = at
                continue
            lamps += [stick(s, [at, at + up(.03)], .070 * size, "8a6a3c"), stick(s, [at + up(.03), at + up(.17)], .056 * size, "ffc868", glow=.9), stick(s, [at + up(.17), at + up(.24)], .074 * size, "8a6a3c", r1=.014)]
            spots.append((i, j, at + V((0, -.10, .10 * size))))
    return wall, lamps, spots, empty


STRIP = lambda q: ink.grade(q, expose=1.75, sat=1.15, tint="fff0e0")


@scene("FenFerry", "thousand")
def one_for_each(p, s):
    """A hall full of lamps, one for each who was lost. He who lights them stands with his back to us, and stays before the one place that is empty."""
    eye = (.25, -4.3, 1.75)
    p.eye(s, eye, (.10, 1.2, 1.72), 56)
    on = Place(eye, (.10, 1.2, 0))
    s.air("7a68c8", .5)
    s.sun(.9, "a9a0ff", -40, 40)
    wall, lamps, spots, gap = lamp_hall(s, .10, .40, 8, .20, .50, 7, (1, 3))
    hook = tail_on(s, gap + V((0, -.12, .45)), .30, .046)
    s.look = look(edge=.9, rim="ffd890")
    h = hood(s).at(-.34, .30, 0).look((.55, 3, 0))
    h.reach("_r", gap + V((-.34, -.30, -.16)), (.7, -.2, -1)).palm("_r", (.2, 1, .3), (0, 0, 1), own=False).fingers("_r", .35)
    fire = tongue(s, h.spot("hand_r") + V((.03, .05, .06)), on, .13)
    p.painting(np.ones((p.h, p.w, 3), F) * ink.rgb("241748"), come=(0, 0, 1.))
    p.people(wall, lambda q: ink.grade(q, expose=.85, sat=.8, tint="c8b0ff"), land=False, come=(0, 0, 1.04), outer=1.)
    p.people(lamps, lambda q: ink.grade(q, expose=.80, sat=.75, tint="e8d4ff"), land=False, come=(0, 0, 1.04), outer=1., inner=.5)
    ring = lambda i, j: abs(i - 1) + abs(j - 3) * 1.3
    for k, (a, b) in enumerate(((9., 99), (5.4, 9.), (2.6, 5.4), (0, 2.6))):       # they come alight from the edges to the gap
        some = [(at, .045, .62) for i, j, at in spots if a <= ring(i, j) < b]
        if some:
            p.glow("ffb850", *some, when=(.05 + .15 * k, .17 + .15 * k))
    p.people([h], lambda q: ink.grade(q, expose=.90, sat=.7, tint="cdb4ff"), land=False, come=(.01, 0, 1.06), outer=2.)
    p.people(hook, STRIP, land=False, come=(0, 0, 1.04), outer=1.2, inner=.5)
    p.people(fire, golden, land=False, come=(.01, 0, 1.06), outer=.8, inner=0)
    p.glow("ffc860", (fire[0].matrix_world @ V(fire[0].data.vertices[3].co), .05, .7))
    p.glow("e4d4ff", (gap + V((0, 0, .14)), .07, .55), when=(.55, .8))
    veil(p, 35, .11)


@scene("FenFerry", "takes")
def his_own_light(p, s):
    """For this one he cannot light a lamp. He breaks the flame off and puts it into the small lamp on his own breast."""
    eye = (.10, -2.35, 1.56)
    p.eye(s, eye, (.10, 0, 1.56), 80)
    on = Place(eye, (.10, 0, 0))
    s.air("7a68c8", .5)
    s.sun(.9, "a9a0ff", -40, 40)
    wall, lamps, spots, empty = lamp_hall(s, -.60, .46, 7, .72, .50, 4, (0, 2), 1.25)
    hook = tail_on(s, empty + V((0, -.12, .45)), .30, .050)
    s.look = look(edge=.9, rim="ffd890")

    def hall(*more):
        """The wall as a picture whole, and what stands before it: (figures, their tone, the ink round them)."""
        a = np.ones((p.h, p.w, 3), F) * ink.rgb("241748")
        for some, tone, line in ((wall, lambda q: ink.grade(q, expose=.9, sat=.8, tint="c8b0ff"), 1.), (lamps, lambda q: ink.grade(q, expose=.95, sat=.85, tint="f4e4ff"), 1.1), (hook, STRIP, 1.3), *more):
            q = finish(s.shoot(p.w, p.h, only=some), **p.finely(dict(outer=line, inner=line / 2)))
            a = ink.over(a, np.dstack([tone(q[..., :3]), q[..., 3]]))
        return a
    dark = lambda q: ink.grade(q, expose=.95, sat=.7, tint="cdb4ff")
    # To the empty place, and it does not stay there.
    h = hood(s).at(.22, .34, 0).look((-2.4, .9, 0)).nod(6)
    hold = empty + V((.20, -.18, .17))
    h.reach("_r", hold, (.2, -.5, -1)).palm("_r", (-1, .3, .1), (0, 0, 1), own=False).fingers("_r", .3)
    light = h.spot("hand_r") + V((-.085, -.03, .035))
    fire = tongue(s, light, on, .15)
    s.lamp(h.spot("hand_r") + V((-.1, -.3, .2)), "ffc060", 9, .05)
    p.painting(hall(([h], dark, 2.), (fire, golden, 1.)), come=(0, 0, 1.04))
    p.glow("ffc860", (light + V((0, -.02, .09)), .05, .8))
    away([h, *fire])
    p.painting(hall(), come=(0, 0, 1.04), when=(.40, .52))
    behind = h.spot("Head").x
    p.glow("ffb850", *((at, .045, .5) for _, _, at in spots if abs(at.x - behind) > .30), alpha=(.8, 1))
    p.glow("ffb850", *((at, .045, .5) for _, _, at in spots if abs(at.x - behind) <= .30 and at.x < .9), when=(.40, .52))
    p.glow("e4d4ff", (empty + V((0, 0, .16)), .05, .6))
    # So he keeps it.
    b = hood(s).at(1.10, .05, 0).look((-.1, -2.6, 0)).nod(22)
    heart = b.root.matrix_world @ V((0, .24, 1.367))
    s.lamp(heart + V((0, -.25, .06)), "ffc060", 8, .05)
    b.reach("_r", heart + V((-.10, -.03, -.075)), (.7, -.3, -1)).palm("_r", (.8, -.1, .25), (0, 0, 1), own=False).fingers("_r", .35)
    b.reach("_l", heart + V((.12, -.02, .01)), (-.7, -.3, -1)).palm("_l", (-.6, -.1, .5), (-.6, 0, -.2), own=False).fingers("_l", .35)
    own = tongue(s, heart + V((0, -.05, -.035)), on, .11)
    p.people([b], dark, land=False, come=(.02, 0, 1.06), outer=2., when=(.44, .58))
    p.people(own, golden, land=False, come=(.02, 0, 1.06), outer=1., inner=0, when=(.54, .66))
    p.glow("ffc860", (heart, .035, 1.), (heart, .14, .55), when=(.56, .80))
    token(p, s, 7, (.045, .80), .18), veil(p, 7, .09)


# ---- the ferrywoman's: whom she could not fetch, and whom she brought ---------------------------------------------------------
def flown(s, hand, up, size=.6, tail=.55):
    """His kite in the air on its string. hand: who holds it. -> the kite, tail and string"""
    hand, up = V(hand), V(up)
    k = kite(s, up, size, 0)[0]
    back = V((up.x - hand.x, up.y - hand.y, 0))
    back = back.normalized() if back.length > .01 else V((1, 0, 0))
    wave = [up - V((0, 0, .75 * size)) + back * (tail * q / 9 * .8) + V((0, 0, -tail * q / 9 * .7 + .05 * size * np.sin(q * 1.5))) for q in range(10)]
    return k, [stick(s, wave, .040 * size, TAIL, r1=.022 * size), stick(s, [hand, hand.lerp(up, .5) - V((0, 0, .05)), up - V((0, 0, .25 * size))], .008, "fff0d0")]


def lake_at(s, on, h=.10, near=2.55):
    """The water, higher than in the game, up to the landing."""
    a, b, low = on(-9, near, h), on(9, near, h), V((0, 0, 2))
    return [sheet(s, "Lake", "8f98d8", [a, b, on(260, 400, h), on(-260, 400, h)]), sheet(s, "Lake", "8f98d8", [a, b, b - low, a - low]), stick(s, [on(u, near - .03, h + .02 * np.sin(u * 5)) for u in np.linspace(-9, 9, 60)], .035, "c9c4f4")]


@scene("LostValley", "seat", "Ferry")
def his_own_place(p, s):
    """The last boat is full. He lifts a child into his own place, gives it the kite, and stays on the bank, smiling."""
    m = V((27.2, .8, s.ground(27.2, .8)))
    eye = m + V((.3, -4.1, 1.62))
    on = Place(eye, m)
    p.eye(s, eye, on(-.25, 0, 1.30), 62)
    lit(s, "Ferry", 62, 24, .9)
    s.without("FF_Plants", "FF_Stone")
    lake = lake_at(s, on)
    bushes = thorns(s, [on(5.4, 3.6, -.3), on(4.4, 3.2, 2.1), on(3.1, 3.0, 2.9), on(2.5, 2.9, 1.9)], .17, 82) + thorns(s, [on(5.6, 2.2, -.3), on(4.0, 2.4, 1.2), on(2.9, 2.5, 1.5), on(2.3, 2.4, .8)], .13, 83)
    tone = lambda q: ink.grade(q, expose=1.25, sat=.62, tint="dcc4ff")
    his = lambda q: ink.grade(q, expose=1.35, sat=.95, tint="eedcff")

    def full(gone):
        """The boat with everybody in it. gone: how far it is from the bank."""
        hull = boat(s, on(-1.75 - gone, 3.25, .02), on.way(-1, .06), 4.7, 1.25, .50)
        w = s.cast("Ferrywoman").clip("Steer", share=.5).hide("FW_Yoke").at(*on(-2.84 - gone, 3.50, .44)).look(on(-9, 2.2))
        them = [s.cast(n).hide("Prop", "Fish").at(*on(u - gone, d, -.42)).look(on(u + 1.5, -2.)) for n, u, d in (("Salter", -2.10, 3.42), ("Customer", -1.62, 3.22), ("Porter", -.84, 3.38))]
        for f in them:
            for q, a in (("_r", 1), ("_l", -1)):
                f.reach(q, (.10 * a, .26, 1.02), (.8 * a, -.3, -.6), own=True).fingers(q, .4)
        kid = small(s, 3, on(-1.22 - gone, 3.16, -.20), 1.0).look(on(.5, -2.))
        face_of(s, hair(s, kid), "glad")
        return hull, w, them, kid

    # He lifts it over the rim.
    hull, w, them, k1 = full(0)
    a = lost(s).at(*on(.86, 2.12)).look(on(-2.2, 2.0)).bow(8)
    kid = small(s, 0, on(.16, 2.36, .62), 1.05).look(on(1.5, .2))
    for q, v in (("_r", 1), ("_l", -1)):
        kid.turn("thigh" + q, (1, 0, 0), 38).turn("calf" + q, (1, 0, 0), -52)
        kid.reach(q, a.spot("upperarm_" + ("l" if q == "_r" else "r")) + V((0, 0, .04)), (.4 * v, -.5, -1))
        a.reach(q, kid.spot("spine_02") + (on.d if q == "_r" else -on.d) * .09 - V((0, 0, .04)), (.5 * v, -.4, -1)).fingers(q, .3)
    face_of(s, hair(s, kid), "glad"), faced(s, a, "glad")
    fly, more = flown(s, a.spot("spine_03") + on.way(.2, -.2) * .12, on(1.72, 2.2, 2.28), .46)
    p.painting(moment(p, s, lake, [*hull, w, *them, k1], small=bushes, edge=0, again=tone), come=(0, 0, 1.05))
    p.people([a, kid], his, come=(0, 0, 1.05))
    p.people(more, KITE, outer=.7, inner=0, come=(0, 0, 1.05)), p.people([fly], KITE, outer=1.5, inner=.8, come=(0, 0, 1.05))
    away([*hull, w, *them, k1, a, kid, fly, *more])

    # And it goes without him.
    hull, w, them, k1 = full(.55)
    a = lost(s).at(*on(1.02, 2.05)).look(on(-.9, -1.2))
    a.nod(-3, 14)
    a.reach("_r", a.spot("upperarm_r") + on.way(-.50, -.12, .62) * .48, (.9, -.1, -1)).palm("_r", (.12, 0, 1), on.way(-.5, -1), own=False).fingers("_r", .04)
    faced(s, a, "glad")
    kid = small(s, 0, on(-.62, 3.16, -.06), 1.05).look(on(1.6, .6))
    kid.reach("_r", kid.spot("Head") + on.way(.16, -.10, .30), (.6, -.3, -.6)).fingers("_r", .9)
    hair(s, kid)
    face_of(s, kid, "glad")
    fly, more = flown(s, kid.spot("hand_r"), on(-.30, 2.7, 2.34), .46)
    p.painting(moment(p, s, lake, [*hull, w, *them, k1, kid], small=bushes, edge=0, again=tone), come=(0, 0, 1.05), when=(.42, .54))
    p.people([a], his, come=(0, 0, 1.05), when=(.42, .54))
    p.people(more, KITE, outer=.7, inner=0, come=(0, 0, 1.05), when=(.42, .54)), p.people([fly], KITE, outer=1.5, inner=.8, come=(0, 0, 1.05), when=(.42, .54))
    p.drift("mote", 18, "f0d8ff", .004, 5, come=(.03, -.03, 1.12), add=True)
    veil(p, 36, .11)


@scene("LostValley", "back", "Ferry")
def nobody_there(p, s):
    """She rows back once more. Nobody stands on the bank."""
    m = V((27.2, .8, s.ground(27.2, .8)))
    eye = m + V((1.1, -1.2, 2.05))
    on = Place(eye, m + V((.2, 4, 0)))
    p.eye(s, eye, on(-.15, 6, 1.25), 60)
    lit(s, "Ferry", 62, 24, .6)
    s.without("FF_Plants", "FF_Stone")
    lake = [sheet(s, "Lake", "8f98d8", [on(-40, -3, .10), on(40, -3, .10), on(260, 400, .10), on(-260, 400, .10)])]
    bank = [ball(s, on(u, 9.6 + d, -.30), (3.6, 1.3, h), "4a3a78", detail=3, rough=.03, seed=k) for k, (u, d, h) in enumerate(((-5.4, .6, .95), (0, 0, .80), (5.2, .5, 1.0)))]
    wood = []
    for k, (u, h) in enumerate(((-7.2, 3.4), (-5.0, 4.4), (-3.1, 3.0), (2.6, 3.2), (4.5, 4.6), (6.9, 3.6))):
        wood += thorns(s, [on(u - 1.4, 10.6, 0), on(u - .8, 10.3, h * .8), on(u + .3, 10.2, h), on(u + 1.5, 10.2, h * .6), on(u + 1.9, 10.3, .1)], .24, 90 + k)
    post = [stick(s, [on(.95, 8.5, -.3), on(.95, 8.5, 1.5)], .09, "6b4a3a"), *rope(s, [on(.95, 8.42, 1.25), on(.72, 8.38, .85), on(.60, 8.35, .55)], .035, "c9b48a")]
    hull = boat(s, on(-.95, 3.0, .02), on.way(.16, 1), 4.2, 1.35, .50)
    w = s.cast("Ferrywoman").clip("Steer", share=.5).hide("FW_Yoke").at(*on(-1.05, 2.6, .18)).look(on(7, 30))
    bend(w, "Head", (0, 0, 1), -16)
    s.lamp(on(-.2, 6.2, 1.6), "ffc070", 90, .2, shadow=False)
    p.painting(moment(p, s, [*lake, *bank], [*hull, w, *post], small=wood, edge=0, land=lambda q: ink.grade(remembered_as(q), expose=.85)), come=(0, 0, 1.06))
    p.glow("ffd8a0", (on(-.05, 9.0, 1.0), .11, .50), alpha=(.9, .5))
    p.drift("mote", 14, "f0d8ff", .004, 5, come=(.03, -.03, 1.12), add=True)
    veil(p, 37, .11)


@scene("LostValley", "passenger", "Ferry")
def another_night(p, s):
    """Another night, the same boat. Its only passenger wears a dark hood and a small lamp on the breast, and wants to go to the king's city."""
    m = V((27.2, .8, s.ground(27.2, .8)))
    eye = m + V((.3, -1.6, 1.45))
    on = Place(eye, m + V((0, 2.4, 0)))
    p.eye(s, eye, on(-.05, 0, 1.28), 62)
    lit(s, "Ferry", 62, 24, .45)
    s.without("FF_Plants", "FF_Stone")
    lake = [sheet(s, "Lake", "7d84cc", [on(-60, -3, .10), on(60, -3, .10), on(260, 400, .10), on(-260, 400, .10)])]
    # The king's city far off on its rock, lights in its windows.
    far, x0 = 46, -21
    tops = ((-15, 0), (-14, 2.4), (-11, 3.2), (-10.6, 7.6), (-9.8, 9.2), (-9, 7.6), (-8.8, 4.6), (-5.4, 5.6), (-5.2, 11.8), (-4.1, 15.2), (-3, 11.8), (-2.8, 7.4), (-.4, 8.2), (-.2, 14.6), (1.2, 19), (2.6, 14.6), (2.8, 7.6), (5, 6.4), (5.2, 10.2), (6.1, 12), (7, 10.2), (7.2, 4.8), (10.5, 3.2), (13, 1.8), (15, 0))
    city = [sheet(s, "City", "5a4a9c", [on(x0 + u, far, .1 + h * .62) for u, h in tops])]
    windows = [(on(x0 + u, far - .5, .1 + h * .62), .006, .9) for u, h in ((-9.8, 6.6), (-4.1, 10), (-4.2, 8), (1.2, 13.4), (1.1, 10.6), (1.3, 8.2), (6.1, 8.2), (-7, 3.2), (4, 4.4))]
    hull = boat(s, on(.10, .55, .02), on.way(-1, .08), 4.4, 1.25, .50)
    w = s.cast("Ferrywoman").clip("Steer", share=.5).hide("FW_Yoke").at(*on(1.20, .80, .22)).look(on(-6, .9))
    h = hood(s).at(*on(-.78, .66, -.30)).look(on(-3.0, -2.2)).nod(6)
    for q, a in (("_r", 1), ("_l", -1)):
        h.reach(q, (.12 * a, .26, 1.00), (.8 * a, -.3, -.6), own=True).fingers(q, .4)
    heart = h.root.matrix_world @ V((0, .22, 1.367))
    s.lamp(heart + on.d * -.3, "ffc060", 7, .05)
    night_ = lambda q: ink.grade(remembered_as(q), expose=.70)
    p.painting(moment(p, s, [*lake, *city], [*hull, w, h], land=night_, edge=0, again=lambda q: ink.grade(q, expose=1.15, sat=.62, tint="c8b4ff")), come=(.02, 0, 1.06), when=None)
    p.glow("ffcf80", *windows, alpha=(.5, 1))
    p.glow("ffc860", (heart, .030, 1.), (heart, .12, .5), alpha=(.5, 1))
    p.glow("ffc860", (V((heart.x, heart.y, 0)) + V((0, 0, m.z - .55)), .06, .35), alpha=(.3, .8))
    clasp(p, s, 12, (.90, .80), .20), veil(p, 38, .11)


# ---- the hounds': they knew him --------------------------------------------------------------------------------------------
def asleep_in_his_chair(s, seat, face, nod=30):
    """The old king in his chair, his head on his breast. -> the chair, the rug, he, his crown"""
    throne = chair(s, seat, face)
    k, c = king(s, age=5)
    yaw = np.degrees(np.arctan2(-face.x, face.y))
    k.at(0, 0, 0, yaw=yaw)
    for q, side in ((1, "_r"), (-1, "_l")):
        k.aim("thigh" + side, "calf" + side, (.16 * q, 1, .0)).aim("calf" + side, "foot" + side, (.02 * q, .10, -1)).aim("foot" + side, "ball" + side, (.12 * q, 1, -.45))
    k.at(*(seat + V((0, 0, .62)) - face * .06 - k.spot("pelvis")), yaw=yaw)
    k.bow(10).nod(nod, 8)
    put_on(k, c)
    cover, by = rug(s, seat, face), V((face.y, -face.x, 0))
    for q, side in ((1, "_r"), (-1, "_l")):
        k.reach(side, seat + by * .30 * q + face * .24 + V((0, 0, .90)), (.9 * q, -.3, -.2)).palm(side, face, V((0, 0, -1)), own=False).fingers(side, .3)
    return throne, cover, k, c


def wags(f, a, lift=-62):
    """The tail up and out to one side, more with every joint. a: degrees."""
    f.turn("tail_1", (1, 0, 0), lift).turn("tail_2", (1, 0, 0), lift * .2)
    for i in range(1, 6):
        f.turn(f"tail_{i}", (0, 1, 0), a * (.45 if i == 1 else .25))
    return f


def swish(s, at, on, a=66, far=.40):
    """The two little arcs beside a tail that wags. at: where it begins."""
    at, out = V(at) + V((0, 0, .05)), []
    for k in (-1, 1):
        for r, w in ((far, 17), (far + .09, 11)):
            out.append(stick(s, [at + on.r * np.sin(np.radians(q)) * r * k + V((0, 0, np.cos(np.radians(q)) * r)) for q in np.linspace(a - w, a + w, 9)], .011, "f4ecff", glow=.8))
    return out


@scene("OldCapital", "wag", "Room")
def they_know_him(p, s):
    """Night. Somebody in a dark hood comes into the king's hall. The hounds lift their heads, and wag their tails."""
    eye = V((-1.9, -1.35, 1.52))
    door = V((6.3, 3.5, 0))
    on = Place(eye, eye + (door - eye).normalized() * 2.9 * V((1, 1, 0)).length / 1.414)
    on.m.z = 0
    p.eye(s, eye, on(.02, 2.4, .72), 58)
    chamber(s, moon=1.3, fire=.0)
    s.without("Room_Table", "Room_Candles", "Room_Stands")
    s.lamp(on(-.3, -1.5, 2.6), "b9a4ff", 90, .6, shadow=False)
    s.lamp((5.6, 3.5, 2.2), "d8ccff", 90, .4, shadow=False)
    throne, cover, k, c = asleep_in_his_chair(s, on(1.62, 1.25), on.way(-1, .10))
    light = [sheet(s, "Outside", "cfc0ff", [(6.95, 2.3, 0), (6.95, 4.7, 0), (6.95, 4.7, 3.6), (6.95, 2.3, 3.6)], glow=1.1), sheet(s, "Beam", "8a72d8", [(6.3, 2.75, .012), (6.3, 4.25, .012), (.9, 2.6, .012), (1.5, .9, .012)], glow=.5)]
    h = hood(s).at(5.3, 2.98, 0).look(eye).nod(4)
    heart = h.root.matrix_world @ V((0, .24, 1.367))
    dark = lambda q: ink.grade(q, expose=.80, sat=.7, tint="b8a0ff")
    places = ((on(-.72, .35), on(-.30, 4)), (on(.42, .50), on(.15, 4)))
    for step, a in enumerate((0, 1, -1, 1, -1)):
        dogs = []
        for i, (name, (at, to)) in enumerate(zip(("Dawn", "Dusk"), places)):
            f = s.cast(name).hide("HoundDuskFlame").clip("Lie" if step == 0 else "Idle", share=1. if step == 0 else .3).at(*at, size=.64).look(to)
            bare(f, "shards")
            dogs.append(wags(f, a * 34 * (1 if i == 0 else -1)) if step else f)
        when = None if step == 0 else (.26 + .13 * (step - 1), .31 + .13 * (step - 1))
        p.painting(moment(p, s, [*throne], [k, *cover], gold=[c], small=light, pale=dogs), come=(0, 0, 1.04), when=when)
        tails = [f.spot("tail_1") for f in dogs]
        away(dogs)
    p.people([h], dark, come=(0, 0, 1.04), outer=1.6, alpha=(1, 1))
    p.people([q for at in tails for q in swish(s, at, on)], land=False, come=(0, 0, 1.04), outer=0, inner=0, when=(.28, .36))
    p.glow("ffc860", (heart, .022, 1.), (heart, .08, .6))
    p.glow("d8ccff", ((6.3, 3.5, 1.5), .11, .35))
    token(p, s, 8, (.06, .82), .18), veil(p, 39)


@scene("OldCapital", "worn", "Valley")
def on_his_own_head(p, s):
    """The hooded one lifts the king's crown onto his own head; and before him, as long as he looks, stands the lost one with his kite."""
    x, y, z = -8.2, -31.2, s.ground(-8.2, -31.2)
    eye = V((x + .35, y + 4.3, z + 1.35))
    p.eye(s, eye, (x - .02, y - .8, z + 2.02), 41)
    lit(s, "Valley", 150, 30, .55, .8)
    s.without("LV_Glow", "LV_Kite")
    s.look = look(edge=1.1, rim="ffd890")
    h = hood(s).at(x + .34, y + .55, z).look((x - .2, y - 3, 0)).nod(-10)
    head = h.spot("Head")
    c = put_crown(s, h)
    q = [c.objects[0].matrix_world @ v.co for o in c.meshes for v in o.data.vertices]
    mid, low = sum(q, V()) / len(q), min(v.z for v in q)
    for side, k in (("_r", -1), ("_l", 1)):
        h.reach(side, V((mid.x + .165 * k, mid.y + .03, low + .02)), (-.9 * k, .1, -.7)).palm(side, (.1 * k, -.25, 1), (-k, 0, 0), own=False).fingers(side, .25)
    a = lost(s).at(x - .66, y - 2.1, z + .95, size=1.05).look(eye, 8)
    a.reach("_l", a.spot("Head") + V((.34, .15, .30)), (.9, -.3, -.8)).fingers("_l", .9)
    faced(s, a, "glad")
    fly, more = flown(s, a.spot("hand_l"), V((x + .30, y - 2.2, z + 3.46)), .78, .8)
    at = a.spot("chest")
    p.back([h, c, a], lambda q: ink.grade(remembered_as(q), expose=.74), come=(0, 0, 1.05))
    p.painting(ink.rays(p.w, p.h, "ffd890", p.on(at), range(0, 360, 20), .040, .60, .42, 2), add=True, alpha=(.1, 1), come=(0, 0, 1.))
    p.glow("e8c4ff", (at, .34, .75), alpha=(.2, 1))
    p.people([a], lambda q: ink.grade(q, expose=1.35, sat=.95, tint="f0dcff"), come=(0, .02, 1.03), alpha=(.05, .85), outer=1.1)
    p.people(more, KITE, come=(.01, .02, 1.03), alpha=(.1, 1), outer=.7, inner=0)
    p.people([fly], KITE, come=(.01, .02, 1.03), alpha=(.1, 1), outer=1.5, inner=.8)
    p.drift("splinter", 50, "f0dcff", .012, 5, come=(0, .10, .85))
    p.people([h], lambda q: ink.grade(q, expose=.95, sat=.6, tint="b8a0ff"), come=(0, -.01, 1.05), outer=2.)
    p.people([c], golden, come=(0, -.01, 1.05))
    p.glow(GOLD, (c.root.matrix_world.translation, .10, .5), alpha=(.3, 1))
    veil(p, 40)


# ==== page 1, they come to themselves: by day, and what was violet gets its own colours back while one looks ==================
ILL = lambda q: ink.grade(q, expose=.95, sat=.22, tint="a276ff")
WARM = lambda q: ink.grade(q, expose=1.06, sat=1.08, tint="fff0dc")


def still(p, s, *groups):
    """A moment by day, whole, as `moment` does it for the memories. groups: figures, their tone (or None), the ink round them."""
    everybody = [f for some, *_ in groups for f in some]
    a = finish(s.shoot(p.w, p.h, behind=everybody), **p.finely(dict(bg="000000", brush=3.2, outer=1.1, inner=.6, far=45, haze=getattr(s, "haze", None))))
    walls = [o for o in s.land if not o.hide_render and o.type == "MESH"]
    for some, tone, line in groups:
        rest = [o for t in everybody if t not in some for o in (t.objects if hasattr(t, "objects") else [t])]
        q = finish(s.shoot(p.w, p.h, only=some, holdout=[*walls, *rest]), **p.finely(dict(outer=line, inner=line / 2)))
        a = ink.over(a, np.dstack([tone(q[..., :3]) if tone else q[..., :3], q[..., 3]]))
    return a


def cloaks(p, s, you, others=(), when=None, come=(0, 0, 1.05), outer=2.):
    """Over a whole moment (`still`) the cloth of your cloaks once more, as layers that take the players' own colours. others: what may stand before you."""
    from scenes import white
    how = p.finely(dict(outer=outer, inner=outer / 2))
    walls = [*(o for o in s.land if not o.hide_render and o.type == "MESH"), *(o for t in others for o in (t.objects if hasattr(t, "objects") else [t]))]
    for f in you:
        back = white(f)
        shot = s.shoot(p.w, p.h, only=[f], holdout=[*walls, *(o for g in you if g is not f for o in g.objects)])
        back()
        a, cloth = finish(shot, **how), ink.resize(np.ascontiguousarray(shot.rgba[..., 3]), p.w, p.h, "triangle")
        if cloth.max() > .02:
            p.put(np.dstack([a[..., :3], np.clip(cloth, 0, 1)]), come, when=when, dye=f.dye)


def heals(p, f, when, tone=WARM, ember=None, **how):
    """Over its violet self, drawn before, come its own colours. ember: what glows in it then, where it was violet."""
    if ember:
        f.paint(only=("echo",), flat=lin(ember))
    how = {"come": (0, 0, 1.05), "outer": 2., **how}
    p.people([f], tone, when=when, **how)
    return f


def you_two(s, a, b, to, clip="Guard_Idle", shares=(.2, .6)):
    """You two as you are now, in your masks, swords on your backs. a, b: where you stand. to: where each of you looks."""
    out = []
    for i, (at, look_at) in enumerate(zip((a, b), to)):
        out.append(guard(s, bool(i), sword=False).clip(clip, share=shares[i]).at(*at).look(look_at))
    return out


def armed(s, you, strip=True, **how):
    """The swords on your backs, when you stand as you should; the strip of the tail is on the first one's."""
    for g in you:
        slung(s, g)
    if strip:
        grip_strip(s, you[0], **how)
    return you


def hearth(s):
    """The place in the forge where the pangolin once baked the bread of the town."""
    m = V((-6.4, -46.6, s.ground(-6.4, -46.6)))
    return m


@scene("LastSpan", "uncurls", "Forge")
def rolls_open(p, s):
    """It rolls open. Its violet goes, and the fire in it burns low and warm."""
    m = hearth(s)
    eye = V((-1.2, -43.2, m.z + 1.50))
    on = Place(eye, m)
    p.eye(s, eye, on(.25, 0, 1.12), 74)
    lit(s, "Forge", 50, 26, .9)
    a = s.cast("Pangolin").clip("Uncurl", share=0.).at(*on(-.95, 1.5), size=1.45).look(on(6, -2.2))
    you = armed(s, you_two(s, on(1.75, .35), on(2.55, .75), (on(-1.5, .9), on(-1.5, .6))))
    p.painting(still(p, s, ([a], ILL, 2.)), come=(0, 0, 1.05))
    b = s.cast("Pangolin").clip("Uncurl", share=.34).at(*on(-.95, 1.5), size=1.45).look(on(6, -2.2))
    away([a])
    p.painting(still(p, s, ([b], ILL, 2.)), come=(0, 0, 1.05), when=(.24, .32))
    away([b])
    c = s.cast("Pangolin").clip("Uncurl", share=1.).at(*on(-.95, 1.5), size=1.45).look(on(6, -2.2))
    c.turn("neck", (1, 0, 0), -10)
    s.lamp(c.spot("body") + V((0, 0, -.45)) + on.d * -.9, "ff9a3c", 60, .2)
    p.painting(still(p, s, ([c], ILL, 2.)), come=(0, 0, 1.05), when=(.38, .46))
    heals(p, c, (.52, .88), ember="ff8a2c")
    p.glow("ff8a30", ((.352, .455), .085, .55), ((.352, .455), .022, .6), when=(.60, .95))
    p.people(you, come=(.01, 0, 1.05), outer=2.)
    p.drift("ember", 26, "ffb060", .006, 9, come=(.01, -.05, 1.1), add=True)


@scene("LastSpan", "gives", "Forge")
def warm_hands(p, s):
    """You two warm your hands at its side, and in the light of the embers lies the point of the crown."""
    m = hearth(s)
    eye = V((-7.9, -49.6, m.z + 1.34))
    on = Place(eye, m)
    p.eye(s, eye, on(0, 0, 1.10), 56)
    lit(s, "Forge", 50, 26, .55)
    embers = on(0, -.92, .48)
    s.lamp(embers + V((0, 0, .30)), "ff9a3c", 46, .15)
    a = s.cast("Pangolin").clip("Uncurl", share=1.).paint(only=("echo",), flat=lin("ff8a2c")).at(*on(.55, -1.95, -.62), size=1.25).look(on(-9, -2.05))
    you = you_two(s, on(-.52, .05), on(.50, .12), (on(.10, -1.6), on(-.25, -1.6)))
    for i, g in enumerate(you):
        g.bow(13).nod(12, (-8, 8)[i])
        for side, k in (("_r", 1), ("_l", -1)):
            shoulder = g.spot("upperarm" + side)
            goal = shoulder.lerp(embers + V((0, 0, .34)), .58) + on.r * (.0) - V((0, 0, .06))
            g.reach(side, goal, (.7 * k, -.3, -1)).palm(side, (embers + V((0, 0, .5)) - goal).normalized(), (0, 0, -1), own=False).fingers(side, .05)
    armed(s, you, strip=False)
    p.back([*you, a], come=(0, 0, 1.05))
    p.people(you, WARM, come=(0, -.01, 1.05), outer=2.)
    p.people([a], WARM, come=(0, .015, 1.05), outer=2.)
    at = embers + V((0, 0, .36))
    p.glow("ff8a30", (embers + V((0, 0, .1)), .26, .65), alpha=(.6, 1))
    shine(p, [shard(s, 6, at, 2.0)], at, .10, .7)
    p.drift("ember", 24, "ffb060", .008, 9, come=(.0, -.07, 1.1), add=True)


def baked(s, at, on, size):
    """A long loaf with three cuts, as the camera sees it from the side."""
    at, out = V(at), [ball(s, V(at), (size * 1.55, size * .85, size * .70), "b87438", detail=3)]
    out[0].matrix_world = Matrix.Translation(V(at)) @ Matrix.Rotation(np.arctan2(on.r.y, on.r.x), 4, "Z") @ Matrix.Translation(-V(at)) @ out[0].matrix_world
    for k in (-.75, 0, .75):
        line = []
        for t in np.linspace(-1, 1, 9):
            u, v = k * size + t * size * .20, -t * size * .42 - size * .18
            h = size * .72 * max(0., 1 - (u / (size * 1.55)) ** 2 - (v / (size * .85)) ** 2) ** .5
            line.append(at + on.r * u + on.d * v + V((0, 0, h)))
        out.append(stick(s, line, size * .075, "f0d29a", r1=size * .05))
    return out


@scene("LastSpan", "bread", "Forge")
def as_long_ago(p, s):
    """A little loaf on its warm plates, as long ago."""
    m = hearth(s)
    eye = V((-3.6, -44.6, m.z + 1.78))
    on = Place(eye, m)
    p.eye(s, eye, on(.05, 0, 1.28), 46)
    lit(s, "Forge", 50, 26, .8)
    a = s.cast("Pangolin").clip("Uncurl", share=1.).paint(only=("echo",), flat=lin("ff8a2c")).at(*on(.55, .80, -.18), size=1.35).look(on(-9, .2))
    a.turn("neck", (0, 0, 1), -16)
    top = max((o.matrix_world @ v.co for o in a.meshes for v in o.data.vertices), key=lambda q: q.z)
    dg = bpy.context.evaluated_depsgraph_get()
    spots = []
    for u in (-.10, .32):
        ok, at, n, *_ = bpy.context.scene.ray_cast(dg, on(u, .62, 4.), V((0, 0, -1)), distance=6)
        spots.append(at if ok else on(u, .62, 1.3))
    bread = [*baked(s, spots[0] + V((0, 0, .06)), on, .17), *baked(s, spots[1] + V((0, 0, .05)), on, .13)]
    g = guard(s, True, sword=False).clip("Guard_Idle", share=.4).at(*on(-1.02, .55)).look(on(.4, .2))
    hand = spots[0] + V((0, 0, .10)) - on.r * .20
    g.bow(6).reach("_l", hand, (-.3, -.3, -1)).palm("_l", on.way(1, 0, -.2), (0, 0, -1), own=False).fingers("_l", .25).nod(10)
    slung(s, g)
    s.lamp(spots[0] + on.d * -.7 + V((0, 0, .1)), "ffb060", 9, .2)
    p.back([a, g, *bread], come=(0, 0, 1.05))
    p.people([a], WARM, come=(0, 0, 1.05), outer=2.)
    p.people([g], WARM, come=(0, 0, 1.05), outer=2.)
    p.people(bread, come=(0, 0, 1.05), outer=1.8)
    steam = []
    for i, q in enumerate(spots):
        for k in range(2):
            steam.append(stick(s, [q + on.r * (.08 * k - .03 + .035 * np.sin(h * 9 + k * 2 + i)) + V((0, 0, .20 + h)) for h in np.linspace(0, .42 - .08 * i, 14)], .010, "fff4e6", glow=.6, r1=.003))
    p.people(steam, come=(0, -.03, 1.05), outer=0, inner=0, alpha=(.1, .7), land=False)
    p.glow("ffb050", (spots[0] - V((0, 0, .25)), .20, .22), alpha=(.4, 1))


def behind(p, s, figures, things, tone=None, **how):
    """Figures of whom `things` hide a part."""
    for o in things:
        s.land.append(o)
    p.people(figures, tone, **how)
    for o in things:
        s.land.remove(o)


# ---- page 3: the sword fits --------------------------------------------------------------------------------------------------
OUTLINE = ((.100, .145), (.138, .130), (.138, .055), (.012, .045), (.012, -.255), (-.040, -.255), (-.040, .045), (-.138, .055), (-.138, .130), (-.078, .145), (-.078, .945), (.095, 1.105))


@scene("LastSpan", "fits", "Forge")
def into_the_old_mould(p, s):
    """One of you lays the sword into the old mould, and it fits. The place beside it is empty. You look at each other."""
    m = hearth(s)
    eye = V((-3.9, -44.7, m.z + 2.30))
    on = Place(eye, m)
    p.eye(s, eye, on(.02, 0, 1.02), 47)
    lit(s, "Forge", 50, 30, .85)
    top, up = .86, V((0, 0, 1))
    table = [*block(s, on(0, -.52, .0), on.r, on.d, (1.62, 1.06, top - .10), "5b4a5e"), *block(s, on(0, -.52, top - .10), on.r, on.d, (1.84, 1.46, .10), "8d7f92")]
    way = on.way(.0, -1)
    side = V((way.y, -way.x, 0))

    def pit(at, k=1., colour="1d1426", h=.004, glow=0.):
        mid = V((.008, .42, 0))
        return sheet(s, "Pit", colour, [at + side * (mid.x + (x - mid.x) * k) + way * (mid.y + (z - mid.y) * k) + up * h for x, z in OUTLINE], glow)
    a_, b_ = on(-.42, -.06, top), on(.42, -.06, top)
    pits = [pit(a_, 1.09, "c9a35c", .003), pit(a_, 1.04, "2a1c34", .006), pit(b_, 1.09, "c9a35c", .003), pit(b_, 1.04, "1a1122", .006)]
    sword = turned(s.cast("Sword"), a_ + up * .012, way, front=(0, 0, 1))
    you = you_two(s, on(-.46, .46), on(.50, .48), (on(-.2, -3), on(.2, -3)))
    a, b = you
    a.bow(22).nod(-18, 52), b.bow(15).nod(-15, -50)
    a.reach("_r", a_ - way * .14 + up * .10 - on.r * .02, (.6, -.3, -.8)).palm("_r", way, V((0, 0, -1)), own=False).fingers("_r", .55)
    a.reach("_l", a_ + way * .10 + up * .10 + on.r * .15, (-.6, -.3, -.8)).palm("_l", way, V((0, 0, -1)), own=False).fingers("_l", .12)
    b.reach("_r", b_ - way * .06 + up * .09 - on.r * .02, (.6, -.3, -.9)).palm("_r", way, V((0, 0, -1)), own=False).fingers("_r", .10)
    grip_strip(s, sword, wind=(-.9, .55), long=.24)
    s.lamp(on(-1.6, -.6, 1.9), "ffa850", 60, .3)
    p.back([*table, *you, sword], come=(0, 0, 1.05))
    p.people(table, come=(0, 0, 1.05), outer=1.8)
    p.people(pits, land=False, come=(0, 0, 1.05), outer=1.2, inner=.5)
    p.people([sword], come=(0, 0, 1.05), outer=1.8, land=False)
    for g in you:                                           # their hands are on top of it, the rest of them behind the table
        behind(p, s, [g], table, come=(0, 0, 1.05), outer=2.)
    p.glow("d9c2ff", (b_ + way * .42 + up * .05, .16, .55), when=(.40, .70))
    p.drift("ember", 20, "ffb060", .006, 9, come=(.02, -.05, 1.1), add=True)


# ---- the cablewright's: let down -----------------------------------------------------------------------------------------------
def by_the_gate(s, back=6.6, high=1.55, u=.15):
    """Before the near gate of the great bridge, where the king once shook his hand."""
    m = V((0, -122.6, s.ground(0, -122.6)))
    eye = m + V((u, back, high))
    s.without("Cable")
    return m, eye, Place(eye, m)


@scene("Fenlight", "lets_down", "Span")
def gently(p, s):
    """He hangs in his last cable. You two let him down, gently, until he stands on his own feet."""
    m, eye, on = by_the_gate(s, 6.2, 1.45)
    p.eye(s, eye, on(-.10, 0, 2.02), 42)
    lit(s, "Span", 48, 34, 1.)
    beam = on(.35, .35, 5.6)
    for step, high in enumerate((1.22, .02)):
        w = wright(s, "LetGo", 60).at(*on(.45, .30, high)).look(on(-.5, -6))
        bend(bend(w, "Torso", (1, 0, 0), -14 if step == 0 else -4), "Head", (1, 0, 0), -30 if step == 0 else -6)
        hook = w.spot("Torso") + V((0, 0, .62)) + on.d * .24
        you = you_two(s, on(-1.28, .10), on(-.32, -.35) if step == 0 else on(-.30, -.05), (on(.6, .2), on(1.2, .2)), shares=(.3, .7))
        a, b = you
        hold = on(-.98, .02, 1.42 if step == 0 else 1.18)
        up = (beam + on.r * -.9 - hold).normalized()
        a.bow(-4).nod(-16 if step == 0 else 0)
        for side, far in (("_r", .0), ("_l", .30)):
            a.reach(side, hold + up * far - on.r * .05, (.5 if side == "_r" else -.5, -.4, -1)).fingers(side, .9)
        ropes = [*rope(s, [hook, V((hook.x, hook.y, 9 + m.z))], .045, "c3c7dc"), *rope(s, [hold - up * .30 - V((0, 0, .25)), hold, hold + up * 6], .035, "c3c7dc"),
                 *rope(s, [hold - up * .30 - V((0, 0, .25)), on(-1.02, -.05, .55), on(-1.10, -.15, .05), on(-1.35, -.35, .04), on(-1.0, -.45, .04), on(-.75, -.2, .04)], .035, "c3c7dc")]
        if step == 0:
            b.nod(-26)
            b.reach("_r", on(.28, .10, 1.62), (.3, -.3, -1)).palm("_r", (0, 0, 1), on.r, own=False).fingers("_r", .15)
            b.reach("_l", on(.18, -.05, 1.52), (-.3, -.3, -1)).palm("_l", (0, 0, 1), on.r, own=False).fingers("_l", .15)
        else:
            b.nod(-10)
            b.reach("_r", on(.12, .22, 1.10), (.3, -.3, -1)).palm("_r", on.way(.6, .1, .7), on.r, own=False).fingers("_r", .15)
            b.reach("_l", on(.10, .02, .96), (-.3, -.3, -1)).palm("_l", on.way(.6, .1, .7), on.r, own=False).fingers("_l", .15)
        armed(s, you)
        when = None if step == 0 else (.34, .46)
        p.painting(still(p, s, (ropes, None, 1.6), ([w], ILL, 2.), (you, None, 2.)), come=(0, 0, 1.05), when=when)
        if step:
            for o in ropes:
                s.land.append(o)
            heals(p, w, (.52, .88), None)
            for o in ropes:
                s.land.remove(o)
        p.people(you, come=(0, 0, 1.05), when=when, outer=2.)
        away([*ropes, w, *you])
    p.drift("mote", 20, "ffe8b0", .005, 3, add=True)


@scene("Fenlight", "looks", "Span")
def his_own_hands(p, s):
    """He looks at his hands."""
    m, eye, on = by_the_gate(s, 2.15, 1.58, .62)
    p.eye(s, eye, on(.04, 0, 1.60), 52)
    lit(s, "Span", 48, 34, 1.)
    w = wright(s, "LetGo", 60).at(*on(.10, .10)).look(on(-.25, -4))
    bend(bend(w, "Torso", (1, 0, 0), -6), "Head", (1, 0, 0), -27)
    for side, k in (("_r", -1), ("_l", 1)):
        arm(w, side, on(.10 + .19 * k, -.42, 1.40), (.5 * -k, -.5, -1), on.way(-.20 * k, -.75, .42))
        flat_hand(w, side)
    eyes = lids(s, w, .62)
    p.back([w], come=(0, 0, 1.05))
    p.people([w, *eyes], come=(0, 0, 1.06), outer=2.)
    p.drift("mote", 16, "ffe8b0", .006, 4, add=True)


@scene("Fenlight", "gives", "Span")
def out_of_his_hand(p, s):
    """He lays what he had kept into yours."""
    m, eye, on = by_the_gate(s, 3.5, 1.55, .1)
    p.eye(s, eye, on(.0, 0, 1.38), 52)
    lit(s, "Span", 48, 34, 1.)
    w = wright(s, "LetGo", 60).at(*on(.86, .10)).look(on(-3, -1.5))
    bend(bend(w, "Torso", (1, 0, 0), -8), "Head", (1, 0, 0), -12)
    at = on(.0, -.12, 1.16)
    arm(w, "_r", at + on.r * .20 + V((0, 0, .03)), (.3, -.4, -1), on.way(-1, 0, -.05))
    opened_hand(w, "_r")
    you = you_two(s, on(-.62, .05), on(-1.16, .42), (on(1.4, -.6), on(1.2, -.5)))
    a, b = you
    a.bow(7).nod(8), b.nod(6)
    for side, d in (("_r", -.05), ("_l", .07)):
        a.reach(side, at - on.r * .14 + on.d * d - V((0, 0, .11)), (.4 if side == "_r" else -.4, -.3, -1)).palm(side, on.way(1, 0, .15), V((0, 0, 1)), own=False).fingers(side, .2)
    armed(s, you)
    p.back([w, *you], come=(0, 0, 1.05))
    p.people([b], come=(0, 0, 1.05), outer=2.)
    p.people([w], come=(.01, 0, 1.05), outer=2.)
    p.people([a], come=(-.01, 0, 1.05), outer=2.)
    u, v = p.on(at + V((0, 0, .02)))
    clasp(p, s, 11, (u, v), .24)


# ---- the heron's: under its wings ------------------------------------------------------------------------------------------------
def light_of_it(s, at, size=.13, hang=.42):
    """The light the heron carries in its bill. at: its middle."""
    at = V(at)
    return [stick(s, [at + V((0, 0, hang)), at + V((0, 0, size * .8))], .010, "3a2a4c"), ball(s, at, (size, size, size * 1.15), "ffe08a", glow=2.)]


def marsh(s, back=6.4, high=1.5, u=.6):
    m = V((-2.6, -62.6, 0))
    eye = m + V((-back, u, high))
    return m, eye, Place(eye, m)


def heron(s, at, to, clip, share, size=.42):
    return bare(s.cast("Heron").clip(clip, share=share), "crown").at(*at, size=size).look(to)


def round_them(f, close=68, droop=20):
    """Its wings forward round whoever stands before its breast."""
    for side, k in (("r", 1), ("l", -1)):
        f.turn(f"wing_{side}1", (0, 1, 0), droop * k).turn(f"wing_{side}1", (0, 0, 1), close * .55 * k).turn(f"wing_{side}2", (0, 0, 1), close * .55 * k).turn(f"wing_{side}3", (0, 0, 1), close * .35 * k)
    return f


@scene("FenFerry", "folds", "Fen")
def as_round_children(p, s):
    """It sets its light down, and lays its wings round you two as round children."""
    m, eye, on = marsh(s, 7.2, 1.35)
    p.eye(s, eye, on(.0, 0, 1.42), 58)
    lit(s, "Fen", 62, 24, .75, .85)
    h = heron(s, on(.05, 1.15, -.05), on(-.15, -9), "Land", .6, .44)
    round_them(h)
    for i in range(1, 6):
        h.turn(f"neck_{i}", (1, 0, 0), -6).turn(f"neck_{i}", (0, 0, 1), 11)
    h.turn("head", (0, 0, 1), 14)
    you = you_two(s, on(-.42, .32), on(.40, .36), (on(-.2, -5), on(-.1, -5)))
    you[0].nod(2, -14), you[1].nod(2, 16)
    armed(s, you)
    lamp = on(-1.55, -.85, .17)
    s.lamp(lamp + on.d * -.2 + V((0, 0, .5)), "ffc070", 60, .15)
    light = light_of_it(s, lamp, .15, .30)
    p.painting(still(p, s, ([h], ILL, 2.)), come=(0, 0, 1.05))
    heals(p, h, (.42, .85), ember="ffc24a")
    p.people(you, come=(0, -.008, 1.05), outer=2.)
    p.people(light, golden, come=(0, -.012, 1.05), outer=1.6)
    p.glow("ffc060", (lamp, .11, .8), (lamp, .035, .8), alpha=(.6, 1))
    deep_light(p, s, V((lamp.x, lamp.y, 0)) - on.d * .5, .09, .25, "ffb850", .45)
    p.drift("mote", 30, "ffe08a", .005, 4, add=True)


@scene("FenFerry", "gives", "Fen")
def from_its_bill(p, s):
    """The point of the crown hangs from its bill, down into your hands."""
    m, eye, on = marsh(s, 4.7, 1.45)
    p.eye(s, eye, on(.10, 0, 1.62), 50)
    lit(s, "Fen", 62, 24, .8, .9)
    h = heron(s, on(1.95, .9, -.05), on(-4, -.9), "Idle", .3, .42)
    for i, a in ((0, -8), (1, -13), (2, -13), (3, -10), (4, -6), (5, 0)):
        h.turn(f"neck_{i}", (1, 0, 0), a)
    h.turn("head", (1, 0, 0), -12)
    h.paint(only=("echo",), flat=lin("ffc24a"))
    tip = tip_of(h, "bill")
    at = on(.10, -.05, tip.z - .17)
    move = at - tip
    h.root.matrix_world = Matrix.Translation(V((move.x, move.y, 0))) @ h.root.matrix_world
    bpy.context.view_layer.update()
    you = you_two(s, on(-.46, .0), on(-1.02, .42), (on(1.6, .2), on(1.4, .2)))
    a, b = you
    a.nod(-4), b.nod(-4)
    for side, d in (("_r", -.07), ("_l", .08)):
        a.reach(side, at - V((0, 0, .24)) - on.r * .14 + on.d * d, (.4 if side == "_r" else -.4, -.3, -1)).palm(side, on.way(1, 0, .12), V((0, 0, 1)), own=False).fingers(side, .2)
    armed(s, you)
    p.back([h, *you], come=(0, 0, 1.05))
    p.people([b], come=(-.005, 0, 1.05), outer=2.)
    p.people([h], WARM, come=(.01, 0, 1.05), outer=2.)
    p.people([a], come=(-.01, 0, 1.05), outer=2.)
    shine(p, [shard(s, 7, at, 1.5)], at, .09, .7)
    p.drift("mote", 24, "ffe08a", .006, 5, add=True)


@scene("FenFerry", "follows", "Fen")
def not_afraid(p, s):
    """The small lights in the marsh come nearer. They are not afraid any more."""
    m, eye, on = marsh(s, 6.8, 1.9, -1.4)
    p.eye(s, eye, on(.2, 2, 1.05), 62)
    lit(s, "Fen", 62, 20, .55, .7)
    you = you_two(s, on(-.35, -2.2), on(.42, -2.0), (on(-1.2, 8), on(1.5, 8)), shares=(.15, .7))
    you[0].nod(6, 18), you[1].nod(6, -20)
    armed(s, you)
    b = you[1]
    b.reach("_r", b.spot("upperarm_r") + on.way(.62, .75, -.05) * .54, (.4, -.3, -1)).palm("_r", on.way(.5, .8, .1), V((0, 0, 1)), own=False).fingers("_r", .1)
    p.back(you, come=(0, 0, 1.06))
    rng = np.random.default_rng(11)
    for k, (near, n, size) in enumerate(((9., 9, .010), (5.4, 8, .014), (2.4, 7, .019), (.4, 6, .025))):
        spots = []
        for i in range(n):
            u = (i + .5) / n * 2 - 1
            q = on(u * (3.1 + near * .45) + rng.uniform(-.3, .3), near - abs(u) * 1.2 + rng.uniform(-.5, .5), rng.uniform(.35, 1.25))
            spots += [(q, size, 1.), (q, size * 3.2, .32)]
        p.glow("ffd890" if k % 2 else "ffc878", *spots, when=None if k == 0 else (.14 + .17 * k, .30 + .17 * k))
    hand = b.spot("hand_r") + V((0, 0, .17)) + on.d * .08
    p.people(you, come=(0, -.01, 1.05), outer=2.)
    p.glow("ffe0a0", (hand, .018, 1.), (hand, .07, .5), when=(.66, .84))
    p.drift("mote", 30, "ffe08a", .004, 7, add=True)


# ---- the ferrywoman's: room on the bench --------------------------------------------------------------------------------------
def off(s, f, name):
    """One thing a figure carries, as it is now, by itself. -> the object, its middle, its long axis"""
    o = next(m for m in f.meshes if m.name.startswith(name))
    e = o.evaluated_get(bpy.context.evaluated_depsgraph_get())
    me = bpy.data.meshes.new_from_object(e)
    me.transform(o.matrix_world)
    q = np.array([tuple(v.co) for v in me.vertices])
    mid = (q.max(0) + q.min(0)) / 2
    for _ in range(3):                                      # the middle between its ends, not where most of its corners are
        far = np.linalg.svd(q - mid, full_matrices=False)[2][0]
        d = (q - mid) @ far
        mid = mid + far * (d.max() + d.min()) / 2
    return s.link(bpy.data.objects.new(name, me)), V(mid), V(far)


def laid(o, mid, far, at, way):
    """What `off` took, somewhere else: its middle at a place, its long axis along `way`."""
    o.matrix_world = Matrix.Translation(V(at)) @ far.rotation_difference(V(way).normalized()).to_matrix().to_4x4() @ Matrix.Translation(-mid)
    bpy.context.view_layer.update()
    return o


def near_side(hull):
    """Of a boat that points to the camera's left: what is in front of everybody who sits in it."""
    return [hull[3 * i + 1] for i in range((len(hull) - 2) // 3)] + [hull[-1]]


def on_the_water(s, back=4.6, high=1.55, u=0.):
    """Before the landing with its lanterns."""
    m = V((27.4, 12.6, 0))
    eye = m + V((u, back, high))
    return m, eye, Place(eye, m)


def seated(s, second, at, to, share=.4):
    """One of you in the boat: of whom only what is above its rim can be seen."""
    return guard(s, second, sword=False).clip("Guard_Idle", share=share).at(*at).look(to)


@scene("LostValley", "sits", "Ferry")
def room_on_the_bench(p, s):
    """She lays the oar across the boat, and makes room for you two on the bench."""
    m, eye, on = on_the_water(s, 4.7, 1.62, .1)
    p.eye(s, eye, on(.02, 0, 1.18), 49)
    lit(s, "Ferry", 62, 26, 1.)
    hull = boat(s, on(-.05, .30, .0), on.way(-1, -.16), 4.6, 1.35, .52)
    w = s.cast("Ferrywoman").clip("Steer", share=.5).hide("FW_Yoke").at(*on(.52, .46, .10)).look(on(6, -.9))
    you = you_two(s, on(-1.30, .30, -.10), on(-.66, .48, -.08), (on(1.2, .2), on(1.2, .2)))
    armed(s, you)
    tone = lambda q: q
    p.painting(still(p, s, (hull, None, 1.8), ([w], ILL, 2.), (you, None, 2.)), come=(0, 0, 1.05))
    cloaks(p, s, you, [*hull, w])
    p.people(near_side(hull), land=False, come=(0, 0, 1.05), outer=1.8)
    oar, mid, far = off(s, w, "FW_Oar")
    oar.hide_render = True
    p.people([m_ for m_ in w.meshes if m_.name.startswith("FW_Oar")], ILL, land=False, come=(0, 0, 1.05), outer=2.)
    oar.hide_render = False
    away([w, *you])
    w = s.cast("Ferrywoman").clip("Steer", share=.1).hide("FW_Yoke", "FW_Oar").at(*on(.86, .52, -.46)).look(on(-.35, -6))
    bend(w, "Head", (0, 0, 1), 22)
    laid(oar, mid, far, on(-.42, -.40, .60), on.way(-1, .0, .035))
    for side, u in (("_r", .42), ("_l", .98)):
        arm(w, side, on(u, -.30, .70), (.5 if side == "_r" else -.5, -.5, -1), on.way(-.1, -.8, -.25))
    you = [seated(s, False, on(-.92, .30, -.42), on(.3, -6), .2), seated(s, True, on(-.22, .44, -.42), on(.5, -6), .7)]
    you[0].nod(0, 26), you[1].nod(-6, 34)
    for g in you:
        for q, k in (("_r", 1), ("_l", -1)):
            g.reach(q, (.15 * k, .30, .92), (.8 * k, -.3, -.6), own=True).fingers(q, .4)
    armed(s, you)
    when = (.34, .46)
    bodies = [*you, w]
    for o in (*hull, oar):
        s.land.append(o)
    p.painting(still(p, s, ([w], ILL, 2.), (you, None, 2.)), come=(0, 0, 1.05), when=when)
    for g in you:
        s.land.extend(g.objects)
    heals(p, w, (.52, .88), None)
    for g in you:
        for o in g.objects:
            s.land.remove(o)
    for o in (*hull, oar):
        s.land.remove(o)
    behind(p, s, you, [*hull, oar], come=(0, 0, 1.05), outer=2., when=when)
    p.people(near_side(hull), land=False, come=(0, 0, 1.05), outer=1.8, when=when)
    p.people([oar], land=False, come=(0, 0, 1.05), outer=2., when=when)
    p.glow("ffc070", ((.5, .30), .30, .18), alpha=(.2, 1))
    p.drift("mote", 30, "ffe08a", .005, 4, add=True)


@scene("LostValley", "gives", "Ferry")
def her_clasp(p, s):
    """She holds out what she had kept."""
    m, eye, on = on_the_water(s, 3.6, 1.45, .2)
    p.eye(s, eye, on(.02, 0, 1.24), 35)
    lit(s, "Ferry", 62, 26, 1.)
    hull = boat(s, on(-.05, .30, .0), on.way(-1, -.10), 4.6, 1.35, .52)
    w = s.cast("Ferrywoman").clip("Steer", share=.1).hide("FW_Yoke", "FW_Oar").at(*on(.50, .50, .02)).look(on(-1.3, -3.2))
    bend(bend(w, "Torso", (1, 0, 0), -7), "Head", (1, 0, 0), 4)
    at = on(-.14, -.16, 1.26)
    arm(w, "_r", at + on.r * .17 + on.d * .06 + V((0, 0, .03)), (.5, -.4, -1), on.way(-1, -.35, -.12))
    opened_hand(w, "_r")
    a = seated(s, False, on(-.64, .22, -.30), on(1.2, .1), .2)
    a.nod(-16)
    for side, d in (("_r", -.05), ("_l", .07)):
        a.reach(side, at - on.r * .17 + on.d * d - V((0, 0, .15)), (.4 if side == "_r" else -.4, -.3, -1)).palm(side, on.way(1, 0, .10), V((0, 0, 1)), own=False).fingers(side, .2)
    armed(s, [a])
    p.back([w, a, *hull], come=(0, 0, 1.05))
    for o in hull:
        s.land.append(o)
    p.people([w], come=(.01, 0, 1.05), outer=2.)
    p.people([a], come=(-.01, 0, 1.05), outer=2.)
    for o in hull:
        s.land.remove(o)
    behind(p, s, hull, [*a.objects, *w.objects], come=(0, 0, 1.05), outer=1.8)
    p.people(near_side(hull), land=False, come=(0, 0, 1.05), outer=1.8)
    clasp(p, s, 12, p.on(at + V((0, 0, .08))), .16)
    p.drift("mote", 20, "ffe08a", .006, 5, add=True)


# ---- the hounds': at your feet ----------------------------------------------------------------------------------------------------
def before_the_valley(s, back=3.8, high=1.35, u=-.3):
    m = V((-8.2, -31.2, s.ground(-8.2, -31.2)))
    eye = m + V((u, back, high))
    s.without("LV_Glow", "LV_Kite")
    return m, eye, Place(eye, m)


@scene("OldCapital", "lie_down", "Valley")
def heads_on_your_feet(p, s):
    """They come up growling, smell you, and lay their heads on your feet."""
    m, eye, on = before_the_valley(s, 5.0, 1.25)
    p.eye(s, eye, on(.0, 0, .90), 68)
    lit(s, "Valley", 60, 34, .95)
    for step, (clip, share, far, size) in enumerate((("Creep", .4, 2.35, .74), ("Nudge", .5, 1.62, .74), ("Lie", 1., 1.52, .74))):
        you, dogs = you_two(s, on(-.40, .25), on(.40, .30), (on(-.9, -5), on(.9, -5))), []
        for g, k in zip(you, (-1, 1)):
            g.bow((0, 4, 8)[step]).nod((4, 16, 24)[step], (-20, -18, -14)[step] * k)
        armed(s, you)
        for name, k in (("Dawn", -1), ("Dusk", 1)):
            f = bare(s.cast(name).hide("HoundDuskFlame").clip(clip, share=share), "shards").at(*on((far + .30) * k, .10 if step < 2 else -.30), size=size).look(on(.3 * k, .16 if step < 2 else -.52))
            if step == 2:                                   # the head comes to lie on the feet
                move = on(.44 * k, -.14) - f.spot("jaw")
                f.root.matrix_world = Matrix.Translation(V((move.x, move.y, 0))) @ f.root.matrix_world
                bpy.context.view_layer.update()
            dogs.append(f)
        when = None if step == 0 else ((.22, .32) if step == 1 else (.42, .52))
        p.painting(still(p, s, *(([f], ILL, 2.) for f in dogs), (you, None, 2.)), come=(0, 0, 1.05), when=when)
        cloaks(p, s, you, dogs, when)
        if step == 2:
            for f in dogs:
                behind(p, s, [f], [o for g in you for o in g.objects], WARM if f is dogs[0] else None, come=(0, 0, 1.05), outer=2., when=(.56, .90))
        away([*dogs, *you])
    p.drift("mote", 24, "ffe8b0", .004, 3, add=True)


@scene("OldCapital", "gives", "Valley")
def from_her_mouth(p, s):
    """Dawn has carried the last point but one in her mouth, and lays it before you."""
    from years import wake_hold
    m, eye, on = before_the_valley(s, 3.7, .95)
    p.eye(s, eye, on(.0, 0, .64), 74)
    lit(s, "Valley", 60, 34, .95)
    a = bare(s.cast("Dawn").clip("Lie", share=1.), "shards").at(*on(-1.30, .02), size=.74).look(on(3, -.50))
    b = bare(s.cast("Dusk").hide("HoundDuskFlame").clip("Lie", share=1.), "shards").at(*on(2.05, .85), size=.74).look(on(-3, -.2))
    at = on(.02, -.10, .215)
    g = wake_hold(guard(s, False, sword=False)).at(*on(.80, .10)).look(on(-3, -.5))
    g.bow(24).nod(-6)
    for side, d in (("_r", .10), ("_l", -.08)):
        g.reach(side, at + on.r * .22 + on.d * d + V((0, 0, .04)), (.6 if side == "_r" else -.6, -.3, -.6)).palm(side, on.way(-1, 0, -.1), V((0, 0, 1)), own=False).fingers(side, .25)
    armed(s, [g], wind=(.5, .2))
    p.back([a, b, g], come=(0, 0, 1.05))
    p.people([b], come=(.005, 0, 1.05), outer=2.)
    p.people([g], come=(.01, 0, 1.05), outer=2.)
    p.people([a], WARM, come=(-.01, 0, 1.05), outer=2.)
    shine(p, [shard(s, 8, at, 1.5)], at, .06, .7)
    p.drift("mote", 20, "ffe8b0", .005, 3, add=True)


# ==== page 3: you two ============================================================================================================
def laid_down(s, at, way, strip=False, **how):
    """A sword put down flat. at: where its guard is, way: where its point shows."""
    f = turned(s.cast("Sword"), V(at), V(way).normalized(), front=(0, 0, 1))
    if strip:
        grip_strip(s, f, **how)
    return f


@scene("Fenlight", "edge", "Span")
def at_the_torn_end(p, s):
    """You two where the bridge ends, your legs over the edge. Between you, opened, the letter; and behind it the same bridge, as it is now."""
    from endings import sits as on_a_seat
    from kings_c import unfolded
    z = s.ground(.3, -138.6)
    m = V((0, -140.4, z))
    eye = m + V((.25, 4.5, 1.36))
    on = Place(eye, m)
    p.eye(s, eye, on(.0, 0, .84), 58)
    lit(s, "Span", 40, 30, 1.)
    torn_bridge(s)
    you = []
    for i, (u, turn) in enumerate(((-.62, -24), (.62, 26))):
        g = guard(s, bool(i), sword=False).clip("Guard_Idle", share=.3 + .4 * i)
        q = on(u, .0)
        you.append(on_a_seat(g, q.x, q.y, z + .06, 1., 180 + np.degrees(np.arctan2(eye.x - m.x, eye.y - m.y)) * -1 + turn))
    a, b = you
    a.bow(6).nod(-8, -48), b.bow(6).nod(-8, 48)
    page = on(0, .34, .60)
    letter = unfolded(s, page, on.r, on.way(0, .30, 1), .62)
    a.reach("_r", page - on.r * .33 - V((0, 0, .12)), (.5, -.3, -1)).palm("_r", on.way(.3, 1, .2), on.r, own=False).fingers("_r", .5)
    b.reach("_l", page + on.r * .33 - V((0, 0, .12)), (-.5, -.3, -1)).palm("_l", on.way(-.3, 1, .2), -on.r, own=False).fingers("_l", .5)
    a.reach("_l", on(-1.16, .0, .22), (-.8, -.4, 0)).palm("_l", on.way(-.2, 1), V((0, 0, -1)), own=False).fingers("_l", .1)
    b.reach("_r", on(1.16, -.02, .22), (.8, -.4, 0)).palm("_r", on.way(.2, 1), V((0, 0, -1)), own=False).fingers("_r", .1)
    s1 = laid_down(s, on(-1.50, .02, .17), on.way(-1, -.10), True, wind=(.2, .4))
    s2 = laid_down(s, on(1.50, -.02, .17), on.way(1, -.06))
    p.back([a, b, letter, s1, s2], come=(0, 0, 1.05))
    p.people([s1, s2], come=(0, 0, 1.05), outer=1.8)
    behind(p, s, [letter], [], come=(0, 0, 1.05), outer=1.9, inner=0)
    p.people([a, b], come=(0, 0, 1.05), outer=2.)
    p.drift("mote", 24, "fff0d0", .004, 6, come=(.05, -.02, 1.1), add=True)


@scene("FenFerry", "cold")
def the_only_cold_one(p, s):
    """Now, in the hall of lamps. Only one place is empty, and from its hook hangs a strip of a kite's tail. It is the same as the one on your sword."""
    eye = (.05, -2.25, 1.60)
    p.eye(s, eye, (.05, 1.0, 1.44), 56)
    on = Place(eye, (.05, 1.0, 0))
    s.air("6a5a9c", .55)
    s.sun(1.1, "ffcf9c", -35, 42)
    wall, lamps, spots, gap = lamp_hall(s, .14, .46, 7, .24, .50, 6, (0, 2), 1.25)
    hook = tail_on(s, gap + V((0, -.16, .46)), .30, .050)
    s.lamp(gap + V((.0, -.9, .5)), "ffe2b8", 9, .2)
    at = V((-.25, .46, 1.52))
    a = guard(s, False, sword=False).clip("Guard_Idle", share=.3).at(-.76, .16, 0).look((.9, .25, 0))
    b = guard(s, True, sword=False).clip("Guard_Idle", share=.7).at(1.02, .22, 0).look((-.9, .95, 0))
    sword = turned(s.cast("Sword"), at, (.0, 0, -1), front=(0, -1, 0))
    a.nod(2, 4), b.nod(2, 2)
    a.reach("_r", at + V((.00, -.06, -.20)), (.5, -.4, -1)).palm("_r", (1, .1, .05), (0, 1, 0), own=False).fingers("_r", .35)
    a.reach("_l", at + V((-.02, .06, -.46)), (-.5, -.2, -1)).palm("_l", (1, .1, .05), (0, -1, 0), own=False).fingers("_l", .35)
    b.reach("_r", gap + V((.20, -.17, .18)), (.5, -.3, -1)).palm("_r", (-1, .2, .1), (0, 0, 1), own=False).fingers("_r", .25)
    slung(s, b)
    grip_strip(s, sword, wind=(.12, -.1), long=.30)
    p.painting(np.ones((p.h, p.w, 3), F) * ink.rgb("2c1c30"), come=(0, 0, 1.))
    p.people(wall, lambda q: ink.grade(q, expose=1.1, sat=.9, tint="ffdcc8"), land=False, come=(0, 0, 1.04), outer=1.1)
    p.people(lamps, lambda q: ink.grade(q, expose=1.1), land=False, come=(0, 0, 1.04), outer=1.3, inner=.6)
    p.glow("ffb850", *((q, .040, .42) for _, _, q in spots), alpha=(.6, 1))
    p.glow("b8c4ff", (gap + V((0, 0, .12)), .07, .50), alpha=(.2, 1))
    p.people(hook, land=False, come=(0, 0, 1.04), outer=1.6, inner=.6)
    behind(p, s, [sword], a.objects, come=(.01, 0, 1.06), outer=2.)
    behind(p, s, [a], sword.objects, come=(.01, 0, 1.06), outer=2.)
    p.people([b], land=False, come=(.01, 0, 1.06), outer=2.)


@scene("LostValley", "over", "Valley")
def over_the_water(p, s):
    """She rows you over. Before you, rosy in the morning, lies a valley."""
    z = 9.5
    eye = V((52, -58, z + 1.9))
    on = Place(eye, V((38.5, -68.5, z)))
    p.eye(s, eye, on(0, 30, 2.0), 58)
    lit(s, "Valley", 60, 30, 1.05)
    lake = [sheet(s, "Lake", "b4bdf0", [(-500, -500, z), (500, -500, z), (500, 400, z), (-500, 400, z)])]
    mid, along = on(.45, -11.4), on.way(-1, .62).normalized()
    rng = np.random.default_rng(5)
    for _ in range(26):                                     # light on the water, and the wake
        q, l = on(rng.uniform(-7, 7), rng.uniform(-12.4, 6)), rng.uniform(.5, 1.6)
        lake.append(sheet(s, "Ripple", "dfe2ff" if rng.random() < .7 else "969fe0", [q + on.r * x * l + on.d * y * .05 + V((0, 0, .01)) for x, y in ((-1, 0), (-.3, -1), (.5, -.8), (1, 0), (.4, 1), (-.5, .8))], glow=.25))
    hull = boat(s, mid + V((0, 0, .05)), along, 4.6, 1.4, .52)
    put_ = lambda t, side, h: mid + along * t + V((along.y, -along.x, 0)) * side + V((0, 0, h))
    w = s.cast("Ferrywoman").clip("Steer", share=.5).hide("FW_Yoke").at(*put_(-1.05, .0, .10)).look(put_(40, 0, 0))
    a = guard(s, False, sword=False).clip("Guard_Idle", share=.2).at(*put_(.52, -.12, -.10)).look(put_(30, 12, 0))
    b = guard(s, True, sword=False).clip("Guard_Idle", share=.6).at(*put_(1.30, .12, -.10)).look(put_(30, 12, 0))
    b.reach("_l", b.spot("upperarm_l") + on.way(-1, .45, .34) * .55, (-.5, 0, -1)).fingers("_l", .1)
    a.nod(6, 10)
    armed(s, [a, b], wind=(.7, .2))
    for o in lake:
        s.land.append(o)
    p.back([*hull, w, a, b], haze=("ecc8ea", .36, 50, 170), come=(0, 0, 1.05))
    p.glow("ffe0b0", ((.66, .30), .22, .16), alpha=(.2, 1))
    for o in hull:
        s.land.append(o)
    p.people([w, a, b], come=(.01, 0, 1.06), outer=1.8)
    for o in hull:
        s.land.remove(o)
    behind(p, s, hull, [o for f in (w, a, b) for o in f.objects], come=(.01, 0, 1.06), outer=1.7)
    for o in lake:
        s.land.remove(o)
    p.drift("petal", 30, "ffd6ee", .008, 4, come=(.05, -.04, 1.12))


def the_city(s, on, u, d, size, base=0., colour="b3a0dc"):
    """The king's city far off on its rock, as in `passenger`. -> its outline, a place high up in it"""
    tops = ((-15, 0), (-14, 2.4), (-11, 3.2), (-10.6, 7.6), (-9.8, 9.2), (-9, 7.6), (-8.8, 4.6), (-5.4, 5.6), (-5.2, 11.8), (-4.1, 15.2), (-3, 11.8), (-2.8, 7.4), (-.4, 8.2), (-.2, 14.6), (1.2, 19), (2.6, 14.6), (2.8, 7.6), (5, 6.4), (5.2, 10.2), (6.1, 12), (7, 10.2), (7.2, 4.8), (10.5, 3.2), (13, 1.8), (15, 0))
    return [sheet(s, "City", colour, [on(u + x * size, d, base + h * size) for x, h in tops], glow=.35)], on(u + 1.2 * size, d - 1, base + 13.4 * size)


@scene("OldCapital", "scent", "Valley")
def noses_to_the_wind(p, s):
    """The hounds stand up, hold their noses into the wind, and look up to the city: that is where he went."""
    m, eye, on = before_the_valley(s, 4.9, 1.20, .5)
    p.eye(s, eye, on(.0, 0, 1.25), 60)
    lit(s, "Valley", 60, 34, .95)
    city, top = the_city(s, on, 38, 130, 2.25, -7)
    dogs = []
    for name, (u, d), to, up in (("Dawn", (-.20, -.10), (5, 3.4), 30), ("Dusk", (1.06, .80), (5, 3.0), 34)):
        f = bare(s.cast(name).hide("HoundDuskFlame").clip("Idle", share=.3), "shards").at(*on(u, d), size=.80).look(on(*to))
        f.turn("neck_1", (1, 0, 0), up * .7).turn("neck_2", (1, 0, 0), up * .6).turn("head", (1, 0, 0), up * .8)
        dogs.append(wags(f, 0, -2))
    you = you_two(s, on(-2.12, .10), on(-1.55, .95), (on(5, 3.0), on(5, 3.0)))
    you[0].nod(8), you[1].nod(8)
    armed(s, you, wind=(-.9, .3))
    p.back([*dogs, *you, *city], come=(0, 0, 1.05))
    p.people(city, lambda q: q * .25 + ink.rgb("baa4e0") * .75, come=(0, 0, 1.03), outer=.7, inner=0)
    p.glow("ffbe4a", (top, .040, .75), when=(.30, .55))
    p.glow("fff0c0", (top, .007, 1.), when=(.30, .55))
    p.people(you, come=(0, 0, 1.05), outer=2.)
    p.people(dogs[1:], come=(0, 0, 1.05), outer=2.)
    p.people(dogs[:1], WARM, come=(.01, 0, 1.06), outer=2.)
    p.drift("petal", 34, "ffd0ea", .009, 7, come=(-.12, .02, 1.1))


@scene("OldCapital", "up", "Capital")
def a_small_gold_light(p, s):
    """High up on the stairs of the city goes one small gold light. You two look at each other, and run."""
    m = V((0, 14, s.ground(0, 14)))
    eye = m + V((.6, 5.2, 1.75))
    on = Place(eye, m)
    p.eye(s, eye, on(.0, 0, 2.35), 58)
    lit(s, "Capital", 60, 30, .95)
    steps = []
    for i in range(46):                                     # up to the left, back to the right, as far as one can see
        d, h = 4.0 + i * .62, .26 * (i + 1)
        u = .55 + 1.5 * np.sin(i * .085)
        steps += block(s, on(u, d, -.4), on.r, on.d, (4.6 - .035 * i, .64, h + .4), "9484b8" if i % 2 else "a293c4")
    i = 40
    q = on(.55 + 1.5 * np.sin(i * .085) + .3, 4.0 + i * .62, .26 * (i + 1))
    h = hood(s).at(*q, size=1.25).look(on(3, 60))
    heart = h.spot("chest") + on.r * .25
    first = you_two(s, on(-.85, .1), on(-.10, .25), (on(.8, 30), on(.5, 30)))
    first[0].nod(14), first[1].nod(14)
    armed(s, first)
    p.painting(still(p, s, (steps, None, 1.2), ([h], lambda c: ink.grade(c, expose=.7, sat=.6), .9), (first, None, 2.)), come=(0, 0, 1.05))
    cloaks(p, s, first, [*steps, h])
    away(first)
    second = you_two(s, on(-.85, .1), on(-.10, .25), (on(1.2, -.95), on(-2.2, -.85)))
    armed(s, second)
    p.painting(still(p, s, (steps, None, 1.2), ([h], lambda c: ink.grade(c, expose=.7, sat=.6), .9), (second, None, 2.)), come=(0, 0, 1.05), when=(.36, .44))
    cloaks(p, s, second, [*steps, h], (.36, .44))
    away(second)
    third = [guard(s, bool(k), sword=False).clip("Sprint_Loop", share=.1 + .5 * k).at(*on(u, d, .26 * 2 if d > 4 else 0)).look(on(u + .3, 60)) for k, (u, d) in enumerate(((-.75, 1.5), (.55, 2.2)))]
    armed(s, third, wind=(-.5, .8))
    p.painting(still(p, s, (steps, None, 1.2), ([h], lambda c: ink.grade(c, expose=.7, sat=.6), .9), (third, None, 2.)), come=(0, 0, 1.05), when=(.64, .72))
    cloaks(p, s, third, [*steps, h], (.64, .72))
    p.glow("ffc860", (heart, .007, 1.), (heart, .035, .7), alpha=(.6, 1))
    p.drift("splinter", 18, "e2ccff", .006, 4)
