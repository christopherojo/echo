"""
Between the broken crown and the first step in play: the past gets loose, grows over the kingdom year after year, and in the end the
place where you two fell remembers you. The land here is the one in which the game begins.
"""
import numpy as np

import inkkit as ink
from journey import PLACES
from opening import country, curtain, on_map, on_map_, SHORE, WALL
from drawing import finish
from reign import LOST, tide_of
from scenes import AMBER, CLOAKS, guard, LANDS, lit, look, scene, sheet, sky, stick, TEAL, thorns, turned, V
from stagekit import bpy, CLAUDE, kind_of, land_paint, lin, _mix, _node, _step

LILAC, DEEP, SHADE = "c9a4ff", "8f45ff", "a272f2"


# ---- the seasons --------------------------------------------------------------------------------------------------------
def season(s, kind="spring"):
    """The land's own colours, turned to autumn or laid under snow. Every picture on this land has to say which it wants."""
    for m in {m for o in s.land if o.type == "MESH" for m in o.data.materials if m}:
        land_paint(m, **LANDS["Waking"]["paint"])
        what, nt = kind_of(m), m.node_tree
        body = next((n for n in nt.nodes if n.type == "BSDF_DIFFUSE"), None)
        if kind == "spring" or body is None:
            continue
        colour = body.inputs[0].links[0].from_socket
        grey = _node(nt, "RGBToBW")
        nt.links.new(colour, grey.inputs[0])
        if kind == "autumn" and what in ("leafy", "ground", "far"):
            ramp = _node(nt, "ValToRGB")
            for e, c, at in zip(ramp.color_ramp.elements, ("6a2f1c", "f0a040"), (.05, .62)):
                e.color, e.position = (*lin(c), 1), at
            nt.links.new(grey.outputs[0], ramp.inputs[0])
            colour = _mix(nt, colour, ramp.outputs[0], dict(leafy=.86, ground=.45, far=.55)[what])
        if kind == "winter":
            colour = _mix(nt, colour, grey.outputs[0], .55 if what != "leafy" else .85)
            up, face = _node(nt, "SeparateXYZ"), _node(nt, "NewGeometry")
            nt.links.new(face.outputs["Normal"], up.inputs[0])
            colour = _mix(nt, colour, lin("f2f4ff"), _step(nt, up.outputs[2], *((.05, .5) if what == "leafy" else (.35, .60)), 0., .92))
        nt.links.new(colour, body.inputs[0])


# ---- the crown is broken: the first of them get loose -------------------------------------------------------------------
def echo(s, name, clip, x, y, share=.5, to=None, turn=0., colour=SHADE, z=None):
    """Somebody who is only remembered."""
    f = s.cast(name, ghost=colour).clip(clip, share=share)
    f.at(x, y, s.ground(x, y) if z is None else z)
    return f.look((*to, 0), turn) if to else f


@scene("Awakening", "loose", "Valley")
def loose(p, s):
    p.eye(s, (-3.4, -26.4, 13.1), (-4.2, -40, 14.1), 58)
    lit(s, "Valley", 120, 24, .55, .7)
    s.without("LV_Glow", "LV_Kite")
    eye = (-3.4, -26.4)
    them = [echo(s, *who, to=eye, z=12.03) for who in (("Kite", "KiteMaker_LookPast", -4.0, -30.4), ("Baker", "Baker_Rest", -6.3, -32.2), ("Miller", "Miller_Rest", -2.2, -32.4), ("Washer", "Washer_Rest", -1.0, -34.6), ("Gold", "Watch", -3.1, -35.8))]
    roots = [q for i, (w, r) in enumerate((((( -9.5, -35, 11.5), (-8.6, -32, 14.6), (-7.4, -29.6, 13.4), (-6.6, -28.2, 12.1)), .20), (((3.5, -36, 11.5), (2.2, -32.5, 15.0), (.2, -29.8, 13.6), (-1.0, -28.6, 12.1)), .24), (((-6, -39, 11), (-7.5, -38, 17.5), (-3.5, -37.4, 19.0), (1.5, -36.8, 16.5)), .30))) for q in thorns(s, w, r, 20 + i)]
    for i in range(7):                                      # where the great one comes out of the ground
        w = .2 + .9 * i
        roots += thorns(s, [V((-6.2, -38.8, 12.0)) + V((np.cos(w) * r, np.sin(w) * r * .9, h)) for r, h in ((.05, .5), (.55, .42), (1.05, .30), (1.6 + .2 * (i % 3), -.05))], .13, 80 + i)
    dark = lambda a: ink.grade(a, expose=.66, sat=.9, contrast=1.22, tint="b48cff", dark="1a0f3c", light="d9a8ff", tone=.35)
    p.back(them + roots, dark, come=(0, 0, 1.05))
    p.glow(DEEP, ((-4.0, -39, 14.6), .34, .8), alpha=(.2, 1))
    p.people(roots, come=(0, -.02, 1.03), after=lambda a: ink.grade(a, expose=.95))
    p.people(them, come=(0, -.01, .90), alpha=(.15, .95), after=lambda a: ink.grade(a, expose=1.08))
    p.glow("f0dcff", *((f.spot("Head") if f.has("Head") else f.root.matrix_world.translation + V((0, 0, 1.5)), .045, .16) for f in them[:3]), alpha=(0, 1))
    p.drift("splinter", 60, "d7a6ff", .013, 5, come=(0, -.05, .88))


# ---- the years ----------------------------------------------------------------------------------------------------------
def grown(places, step, from_=None):
    """What the tangle takes in one step: roots from place to place, and the violet ground round each."""
    def make(s):
        out = []
        q = np.random.default_rng(70 + step)
        for i, (a, b) in enumerate(places):
            a, b = on_map(a), on_map(b)
            side = V((-(b - a).y, (b - a).x, 0)) * q.uniform(-.14, .14)
            for k in range(2):
                way = [a.lerp(b, t) + side * (1 - 2 * k) * 4 * t * (1 - t) + V((0, 0, .34 * abs(np.sin(t * 9 + k)) * (1 - t * .6) + .04)) for t in np.linspace(0, 1.03, 7)]
                out += thorns(s, way, .125 - .04 * k, 100 * step + 10 * i + k)
            for k in range(5):                              # it sends smaller ones out from where it has come to
                w = 2 * np.pi * (k + q.uniform(-.3, .3)) / 5
                r = q.uniform(1.0, 1.7)
                out += thorns(s, [b, b + V((np.cos(w) * r * .4, np.sin(w) * r * .4, .42)), b + V((np.cos(w + .4) * r * .8, np.sin(w + .4) * r * .8, .22)), b + V((np.cos(w + .2) * r * 1.2, np.sin(w + .2) * r * 1.2, .02))], .070, 100 * step + 10 * i + 5 + k)
            for t, r in ((.35, .9), (.7, 1.0), (1., 1.75)):
                c, n = a.lerp(b, t), 26
                out.append(sheet(s, "Stain", ("6f4f98", "7a58a6")[i % 2], [(c.x + np.cos(6.283 * k / n) * r * (1 + (.22 if k % 2 else -.12) * q.uniform(.4, 1.2)), c.y + np.sin(6.283 * k / n) * r * .8 * (1 + (.22 if k % 2 else -.12) * q.uniform(.4, 1.2)), .045 + .004 * step + .001 * i) for k in range(n)]))
        return out
    return make


@scene("Awakening", "reaches")
def reaches(p, s):
    """The king's map as a land once more. The golden light round it breaks, and in the same moment the violet runs over the land."""
    p.eye(s, (0, -19.6, 9.6), (0, .55, -.55), 55)
    s.air("8f86d0", .75)
    s.sun(2.3, "ffe0c0", -58, 34)
    m = country(s)
    outside = tide_of(s, LOST, 1.1, valley=LOST)
    shot = finish(s.shoot(p.w, p.h, only=[m, *outside]), outer=1.5 * p.fine, inner=.8 * p.fine)
    land = ink.over(sky(p, "8f86d0", "2a2560", "a59adc", .5, .3, 5), shot)
    round_ = np.vstack([SHORE, WALL])
    light = lambda some, high=.55, **how: curtain(p, [on_map_(q) for q in some], high, **how)
    held = light(round_)
    p.painting(ink.over(land, held), come=(0, 0, 1.05))
    # It cracks, then it is gone: the land without it comes over the land with it, and its pieces fly.
    q = np.random.default_rng(3)
    cuts = np.sort(q.choice(np.arange(6, len(round_) - 6), 30, replace=False))
    gaps = np.array([[9., 9.] if min(abs(i - c) for c in cuts) < 3 else r for i, r in enumerate(round_)])
    p.painting(ink.over(land, light(gaps, strength=.9)), come=(0, 0, 1.05), when=(.15, .165))
    p.painting(land, come=(0, 0, 1.05), when=(.22, .245))
    for k in range(3):
        bits = np.full_like(round_, 9.)
        for i, (a, b) in enumerate(zip(cuts, cuts[1:])):
            if i % 3 == k:
                bits[a + 3:b - 2] = round_[a + 3:b - 2]
        p.painting(light(bits, .60, thick=.0046), come=((-.004, .003, .001)[k], (.0, .01, -.004)[k], 1.03), end=((-.045, .050, .010)[k], (.10, .13, .07)[k], (1.10, 1.06, 1.16)[k]), when=(.21, .22), alpha=(1, 0))
    p.glow("fff0c0", *((on_map_(r, high=.02), .05, .55) for r in round_[::38]), when=(.17, .215), alpha=(1, 0))
    steps = ([("Valley", "Coast"), ("Valley", "Fen"), ("Valley", "Capital")], [("Coast", "Pans"), ("Fen", "Forge")], [("Pans", "Wood"), ("Forge", "Pass"), ("Capital", "March")])
    taken = []
    for i, way in enumerate(steps):
        a, b = .235 + .23 * i, .43 + .23 * i
        deep = (2.25, 2.55, 2.85)[i]                        # what stood outside the light breaks in from all sides
        p.people(tide_of(s, deep, 1.2, valley=min(deep, 2.4)), land=False, when=(a, b), come=(0, 0, 1.05), outer=1.5, inner=.8)
        p.people([s.cast("Map").show("Map_X", *(f"Map_Tangle_{k + 1}" for k in range(3))).at(0, 0, 0, size=12.)], land=False, when=(a, b), come=(0, 0, 1.05), outer=1.5, inner=.8)
        taken += grown(way, i)(s)                           # with what it took before, which goes on lying over the broken cross
        p.people(taken, land=False, when=(a, b), come=(0, 0, 1.05), outer=1.1, inner=.45)
        p.glow(DEEP, *((on_map(e, high=.03), .10, .55) for _, e in way), when=(a + .05, b + .06))
    # The places themselves stand on in the middle of it, each with a light that is not its own.
    places = s.cast("Map").show(*(f"Map_{n}" for n in PLACES if n != "Valley")).at(0, 0, 0, size=12.)
    p.people([places], land=False, come=(0, 0, 1.05), outer=1.5, inner=.8, after=lambda a: ink.grade(a, sat=.8, tint="e0d0ff"))
    p.glow("e4ccff", *((on_map(n, high=.05), .030, .75) for n in PLACES if n != "Valley"), when=(.55, .98))
    p.drift("splinter", 46, "d7b6ff", .007, 4, come=(0, -.08, 1.08))


# ---- one village, four times --------------------------------------------------------------------------------------------
# Who lives there and what they do; in the last year their echoes stand in the same places and do the same.
LIFE = (("Baker", "Baker_Give", -11.0, -127.6, (-13.2, -126.4)), ("Customer", "ShopIdle", -12.6, -126.6, (-10.9, -127.6)), ("Washer", "Washer_HangUp", -15.4, -132.4, (-13.4, -133.6)), ("Miller", "Miller_Rest", -10.6, -131.4, (-13, -121)))
ROOTS = ((((-6.5, -131, -.4), (-8.6, -129.6, 1.9), (-10.8, -128.8, 1.5), (-12.2, -129.4, .0)), .17), (((-20.5, -126, -.4), (-18.4, -126.6, 2.4), (-16.2, -127.6, 1.6), (-14.8, -129.0, .0)), .20),
         (((-18.6, -141, 0), (-17.8, -138, 4.6), (-15.6, -136, 5.0), (-13.8, -134.6, 3.1), (-12.2, -133.4, .3)), .26), (((-7.5, -138, -.4), (-9.4, -135, 3.6), (-11.8, -132.2, 2.4), (-14.8, -130.6, 1.3), (-17.4, -130.8, -.1)), .28))


def village(p, s, k):
    p.eye(s, (-13, -121.0, 3.0), (-13.2, -133.0, .95), 60)
    lit(s, "Waking", (60, 60, -64, 62)[k], (44, 34, 20, 24)[k], (1.1, 1.0, .9, .7)[k], (1., .95, .9, .9)[k])
    season(s, ("spring", "autumn", "autumn", "winter")[k])
    if k == 3:                                              # the roof has fallen in; its beams stand yet
        s.without("WK_CottageRoof")
        for i in range(4):
            y = -134.4 - 1.7 * i
            stick(s, [V((-18.2, y, 2.7)), V((-21.4, y, (5.2, 4.3, 5.2, 3.4)[i]))], .085, "4a3a44")
        stick(s, [V((-21.4, -134.2, 5.25)), V((-21.4, -138, 5.1))], .09, "4a3a44")
    alive, ghosts = [], []
    for i, (name, clip, x, y, to) in enumerate(LIFE):
        if k == 0 or (k == 1 and i != 3):
            alive.append(s.cast(name).clip(clip, share=.5).at(x, y, s.ground(x, y)).look((*to, 0)))
        if k == 3:
            ghosts.append(echo(s, name, clip, x, y, to=to))
    if k == 1:                                              # she stands before herself, as she was last spring
        ghosts.append(echo(s, "Washer", "Washer_HangUp", -13.9, -129.2, to=(-15.4, -130.6)))
        alive[2].at(-15.5, -130.2, s.ground(-15.5, -130.2)).look((-13.9, -129.2, 0))
    if k == 2:                                              # the war that is long over marches through; whoever still lives there goes
        alive = [s.cast("Porter").clip("PorterStand", share=.5).at(-11.5, -126.4, s.ground(-11.5, -126.4), yaw=20).bow(10), s.cast("Customer").clip("ShopIdle", share=.4).at(-12.7, -126.0, s.ground(-12.7, -126.0), yaw=-6).bow(8)]
        ghosts = [echo(s, who, "Watch", x, y, share, to=(-12.6, -118)) for who, x, y, share in (("Gold", -14.6, -127.6, .25), ("Gold", -15.9, -129.8, .6), ("Gold", -13.6, -130.4, .8), ("Gold", -16.6, -126.4, .4))]
    if k == 3:
        ghosts.append(echo(s, "Gold", "Watch", -14.9, -128.6, to=(-13, -118)))
    roots = [q for i, (w, r) in enumerate(ROOTS[:(0, 1, 2, 4)[k]]) for q in thorns(s, w, r * (1, .7, 1, 1)[k], 40 + i)]
    tone = (lambda a: ink.grade(a, sat=1.18, contrast=1.06, expose=1.04, tint="fff6e4"),
            lambda a: ink.grade(a, sat=1.1, contrast=1.08, expose=.98),
            lambda a: ink.grade(a, sat=.95, contrast=1.14, expose=.80, tint="e2c4f4"),
            lambda a: ink.grade(a, sat=.85, contrast=1.16, expose=.72, tint="b9a4ff"))[k]
    p.back(alive + ghosts + roots, tone, come=(0, 0, 1.))
    if roots:
        p.people(roots, come=(0, 0, 1.), after=lambda a: ink.grade(a, expose=1.35, sat=1.1), outer=1.4)
        p.glow(DEEP, ((-13.5, -134, 1.2), (.20, .20, .28, .42)[k], (.3, .3, .42, .55)[k]))
    if alive:
        p.people(alive, tone, come=(0, 0, 1.), outer=1.4, inner=.45, detail=.6)
    if ghosts:
        p.people(ghosts, come=(0, 0, 1.), alpha=(0, .92), after=lambda a: ink.grade(a, expose=.95, sat=1.1, tint="cfa8ff"), outer=1.4, inner=.4, detail=.45)
        p.glow("e4ccff", *((f.root.matrix_world.translation + V((0, 0, 1.2)), .10, .14) for f in ghosts), alpha=(0, 1))
    p.drift(*(("petal", 26, "ffc6da"), ("petal", 24, "f0903c"), ("splinter", 30, "e0b8ff"), ("mote", 90, "ffffff"))[k], (.014, .016, .014, .010)[k], 6 + k)


for k_ in range(4):
    scene("Awakening", f"age{k_ + 1}", "Waking")(lambda p, s, k=k_: village(p, s, k))


# ---- the world remembers ------------------------------------------------------------------------------------------------
HERE_ = ((1.05, .10), (-1.05, .10))                         # the round stone in the garden in which one wakes; one spot for each of you
MIST = ("a48cdc", .92, 5., 24)


def swords(s, dead=False):
    """Two of the banded swords, as they were left in the stone. dead: with the years on them."""
    out = []
    for i, (x, y) in enumerate(HERE_):
        w = turned(s.cast("Sword", **(dict(tint=("7d76a0", .55, "MULTIPLY")) if dead else {})), (x, y, s.ground(x, y) + .90), ((-.13, .10)[i], (.05, -.08)[i], -1), front=((.3, -.2)[i], 1, 0))
        out.append(w)
        if dead:
            z = s.ground(x, y)
            out.append(stick(s, [V((x + .10 * np.sin(j * 1.4), y + .10 * np.cos(j * 1.4), z + .065 * j)) for j in range(11)], .018, "4a6a44", r1=.006))
    return out


def wake_hold(f):
    """The pose on the knees in which one begins to play (OpeningCast)."""
    known = next((a for a in bpy.data.actions if a.get("of") == "Guard" and a.name.startswith("WakeHold")), None)
    if known is None:
        before, had = set(bpy.data.actions), set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=str(CLAUDE.parent / "OpeningCast/FBX/WakeHold.fbx"))
        for a in set(bpy.data.actions) - before:
            a["of"], a.use_fake_user = "Guard", True
        for o in set(bpy.data.objects) - had:
            bpy.data.objects.remove(o)
        known = next(a for a in set(bpy.data.actions) - before)
        known.name = "WakeHold"
    return f.clip("WakeHold", share=.5)


def kneeling(s, second, x, y, **paint):
    """On the knees, as one begins to play (OpeningCast's WakeHold), both hands on the sword that was left there."""
    g = guard(s, second, sword=False).paint(**paint).paint(only=("echo", "light", "glow"), flat=lin("2a1c4a"), glow=.4)     # nobody looks out of the mask yet
    wake_hold(g)
    g.at(x + (.34 if x > 0 else -.34), y - .40, s.ground(x, y)).look((x * .4, 6, 0))
    for side, up in (("_r", 1.00), ("_l", .92)):
        g.reach(side, (x, y - .10, s.ground(x, y) + up), (.7 if side == "_r" else -.7, -.1, -1)).fingers(side, .8)
    return g.nod(-4)


def garden(p, s, air=.8):
    lit(s, "Waking", 118, 30, .55, air)
    season(s, "spring")


VEIL = lambda a: ink.grade(a, expose=.86, sat=.85, contrast=1.22, tint="b9a0ff", dark="1c1240", light="e2ccff", tone=.30)


@scene("Awakening", "kept", "Waking")
def kept(p, s):
    """The frame of `graves`, a hundred years on: overgrown, and nobody left who comes here."""
    from flight import GRAVE, upright
    p.eye(s, *GRAVE)
    garden(p, s)
    w = upright(s, True)
    p.back(w, VEIL, come=(0, 0, 1.05), haze=MIST, far=14)
    p.people(w, lambda a: ink.grade(a, expose=.92, tint="d8c8ff"), come=(-.01, 0, 1.03))
    p.glow(DEEP, ((0, -1.5, .1), .30, .40), alpha=(0, 1))
    p.drift("petal", 22, "e6d2ff", .010, 3)


def flows(p, ends, colour, when, width=.0052):
    """Light that runs in over the ground, from all sides to where they fell."""
    q = np.random.default_rng(12)
    for i, a in enumerate(ends):
        x, y = HERE_[i % 2]
        b = V((x, y, .06))
        a = V(a)
        side = V((-(b - a).y, (b - a).x, 0)) * q.uniform(-.16, .16)
        w = (when[1] - when[0]) / len(ends) * .8
        p.trail([a.lerp(b, t) + side * 4 * t * (1 - t) for t in np.linspace(0, 1, 40)], colour, width, when=(when[0] + w * i, when[0] + w * i + .22), strength=.9)


@scene("Awakening", "remembers", "Waking")
def remembers(p, s):
    """The light runs in from all over the land, and out of it the place makes the two again."""
    p.eye(s, (.1, 5.3, 1.40), (0, -1.6, 1.02), 56)
    garden(p, s)
    from flight import upright
    w = swords(s, True)
    lie = upright(s, True, only_masks=True)
    p.back([*w, *lie], VEIL, come=(0, 0, 1.04), haze=MIST, far=14)
    p.people(lie, lambda a: ink.grade(a, expose=.98, tint="e4d8ff"), come=(0, 0, 1.04), alpha=(1, 0))
    p.people(w, lambda a: ink.grade(a, expose=.92, tint="d8c8ff"), come=(0, 0, 1.04), alpha=(1, .25))
    flows(p, ((9, -5, .1), (-9, -6, .1), (6, 2.2, .1), (-6, 2.2, .1), (8, -2.6, .1), (-8, -2.2, .1)), LILAC, (.02, .52))
    p.glow(DEEP, *((V((x, y, .5)), .16, .8) for x, y in HERE_), when=(.30, .55))
    # First as the land saw them last, on their feet; then as they come back.
    were = []
    for i, (x, y) in enumerate(HERE_):
        f = guard(s, bool(i)).paint(ghost=LILAC).clip("Guard_Idle", share=.3).at(x * 1.25, y - 2.0, s.ground(x, y - 2.0), size=1.38)
        were.append(f.look((x * .4, 8, 0)))
    p.people(were, land=False, come=(0, .03, .98), when=(.34, .62), alpha=(.62, .30), after=lambda a: ink.grade(a, expose=1.1, sat=.5, tint="cdb0ff"))
    them = [kneeling(s, bool(i), x, y, ghost=LILAC) for i, (x, y) in enumerate(HERE_)]
    p.people(them, land=False, come=(0, 0, 1.04), when=(.60, .92), outer=2.0, after=lambda a: ink.grade(a, expose=.92, sat=1.15, contrast=1.15))
    p.people(w, land=False, come=(0, 0, 1.04), when=(.60, .92), outer=1.8)
    p.glow("f2e4ff", *((f.spot("spine_03"), .13, .30) for f in them), when=(.55, .80))
    p.drift("splinter", 80, "e2c4ff", .010, 8, come=(0, -.03, 1.30))


def eyes(p, s, second):
    """Close up: the mask, and in its slits the light comes on."""
    g = guard(s, second).clip("Guard_Idle", share=.3).at(0, 0, 0)
    h = g.spot("Head")
    p.eye(s, h + (V((.86, 1.02, .02)) if second else V((-.10, 1.25, .10))), h + V((0, .02, .08)), (27, 25)[second])
    s.sun(1.5, "b9a8ff", (62, -62)[second], 34)
    s.air("6a5ab8", .55)
    s.look = look(edge=1., rim=TEAL if second else AMBER)
    colour = TEAL if second else AMBER
    g.nod(12 if not second else 4)
    back = sky(p, "8a70cc", "3a2a78", "a88ae0", .7, .9, 14 + second, .40)
    p.painting(back, come=(0, 0, 1.10))
    off = g.paint(only=("cloth",)).paint(only=("echo", "light", "glow"), flat=lin("2a1c4a"), glow=.4)     # a shroud still, without a colour
    p.people([off], lambda a: ink.grade(a, expose=.62, sat=.7, tint="b9a4ff"), land=False, come=(0, 0, 1.04), outer=2.2, dye=False)
    g.paint(tint=(CLOAKS[second], 1., "MULTIPLY"), only=("cloth",)).paint(only=("echo", "light", "glow"), flat=tuple(lin(colour)), glow=2.2)
    p.people([g], lambda a: ink.grade(a, expose=.92, sat=1.15, contrast=1.1), land=False, come=(0, 0, 1.04), outer=2.2, when=(.25, .50))
    p.glow("ffffff", ((.5, .60), .46, .42), when=(.25, .55), dye=2 if second else 1)
    p.drift("splinter", 20, "e2c4ff", .030, 3 + second, come=(0, .06, 1.15))


scene("Awakening", "eyes1")(lambda p, s: eyes(p, s, False))
scene("Awakening", "eyes2")(lambda p, s: eyes(p, s, True))


@scene("Awakening", "wakes", "Waking")
def wakes(p, s):
    """Whole again. One is up and helps the other; the violet goes from them, and far off the gold stands in the sky."""
    p.eye(s, (1.5, 5.6, 1.55), (-.35, -4.0, .98), 52)
    lit(s, "Waking", 128, 26, 1.0)
    season(s, "spring")
    s.look = look(edge=.9, rim="ffe2b0")
    x, y = -.55, .55
    g = guard(s, sword=False).clip("Plunge_Land", share=.3).at(x, y, s.ground(x, y))
    bx, by = x + 1.18, y - .28
    b = guard(s, True, sword=False).clip("Guard_Idle").at(bx, by, s.ground(bx, by))
    g.look((bx, by, 0), 28), b.look((x, y, 0), -30)
    b.bow(26).nod(6), g.nod(-20)
    mid = (b.spot("spine_03") + g.spot("spine_03")) / 2 + V((0, .10, .02))
    b.reach("_l", mid + V((.05, 0, .05)), (-.3, -.5, -1)).fingers("_l", .45)
    g.reach("_r", mid + V((-.05, 0, -.02)), (.3, -.5, -1)).fingers("_r", .45)
    blades = [turned(s.cast("Sword"), (sx, sy, s.ground(sx, sy) + .92), (t, .05, -1), front=(-.3, 1, 0)) for sx, sy, t in ((x - 1.15, y + .1, -.14), (bx + .85, by - .5, .12))]
    lx, ly = bx + .46, by + .42
    lamp = s.cast("Hood").show("Hood_Lamp")                 # the smallest lamp there is: whoever left it, left it for them
    lamp.at(lx, ly - .205 * 3.2, s.ground(lx, ly) + .10 - 1.367 * 3.2, size=3.2)
    for o in lamp.meshes:                                   # it stands on the ground: without the cord round a neck
        if not o.hide_render:
            import bmesh
            o.data, bm = o.data.copy(), bmesh.new()
            bm.from_mesh(o.data)
            bmesh.ops.delete(bm, geom=[v for v in bm.verts if (o.matrix_world @ v.co).z > s.ground(lx, ly) + .30], context="VERTS")
            bm.to_mesh(o.data)
            bm.free()
    them = [g, b, *blades, lamp]
    p.back(them, lambda a: ink.grade(a, sat=1.15, expose=1.03), come=(0, 0, 1.05), haze=("c4a6e8", .85, 7, 46), far=22)
    p.glow("ffc75a", ((.60, .26), .34, .42), ((.60, .26), .08, .5), alpha=(.1, 1))
    p.glow(DEEP, ((0, -3, .2), .40, .38), alpha=(1, .35))
    p.people(them, lambda a: ink.grade(a, expose=1.25, sat=1.2, contrast=1.1, tint="fff0dc"), come=(-.012, 0, 1.02))
    p.glow(LILAC, *((f.spot("spine_03"), .13, .5) for f in (g, b)), alpha=(1, 0))
    p.glow("ffcf70", ((lx, ly, s.ground(lx, ly) + .14), .06, .7))
    p.drift("splinter", 44, "d9b8ff", .010, 7, come=(0, -.16, 1.05))
    p.drift("petal", 22, "ffe0ec", .009, 9)
