"""The pages between the stages: what the point just won remembers (memories.py), where its light points, what the new land is, and who waits there."""
import numpy as np

import inkkit as ink
from scenes import crown, faced, friend, GOLD, golden, guard, hood, lit, look, lost, moon, scene, sheet, sky, skyline, slung, stick, V
from stagekit import bpy, Matrix

PLACES = {"Valley": (.02, -.40), "Coast": (-.50, -.27), "Pans": (-.66, -.03), "Wood": (-.44, .25), "March": (-.08, .40), "Pass": (.14, .41), "Forge": (.47, .24),
          "Fen": (.56, -.13), "Capital": (.02, .02)}                       # as in Figures/things.py
# stage, from where, to where, points of the crown won so far
ROAD = [("WarFront", (-.23, -.42), "Coast", 1), ("SaltPans", "Coast", "Pans", 2), ("Greenwood", "Pans", "Wood", 3), ("Highmarch", "Wood", "March", 4), ("BuriedPass", "March", "Pass", 4),
        ("Ashforge", "Pass", "Forge", 5), ("Fenlight", "Forge", "Fen", 6), ("LostValley", "Fen", "Valley", 7), ("OldCapital", "Valley", "Capital", 8)]


# ---- what comes again on every page -------------------------------------------------------------------------------------
def stand(s, f, x, y, lift=0., **how):
    return f.at(x, y, s.ground(x, y) + lift, **how)


def shard(s, n, at, size=1.5, tilt=8., turn=0.):
    """One point of the crown, upright in the air with its outer side to the camera."""
    c = s.cast("Crown").show(f"Crown_{n}")
    o = next(m for m in c.meshes if m.name.startswith(f"Crown_{n}"))
    mid = sum((V(v) for v in o.bound_box), V()) / 8
    ahead = s.cam.matrix_world.to_3x3() @ V((0, 0, 1))
    yaw = np.arctan2(ahead.y, ahead.x) - np.arctan2(mid.y, mid.x) + np.radians(turn)
    c.root.matrix_world = Matrix.Translation(V(at)) @ Matrix.Rotation(np.radians(tilt), 4, ahead) @ Matrix.Rotation(yaw, 4, "Z") @ Matrix.Scale(size, 4) @ Matrix.Translation(-mid)
    bpy.context.view_layer.update()
    return c


def shine(p, shards, at, r=.10, strength=.75, when=None, come=(0, .02, 1.)):
    """The point of the crown on top of everything, in its own light."""
    p.glow(GOLD, (at, r * 1.6, strength * .7), alpha=(.2, 1), when=when)
    p.people(shards, come=come, after=golden, when=when, outer=1.6)
    p.glow("fff0c0", (at, r * .5, strength * .55), alpha=(.2, 1), when=when)


def lift(g, high=.42, side="_l", out=.20, ahead=.18):
    """The hand goes up with something on it. -> where that is"""
    axes = g._axes()
    goal = g.spot("Head") + axes @ V((out if side == "_r" else -out, ahead, high))
    g.reach(side, goal, (.8 if side == "_r" else -.8, 0, -1)).palm(side, (0, .5, 1), (0, 1, .3)).fingers(side, .35)
    return g.spot("hand" + side) + V((0, 0, .20))


def from_behind(p, s, where=((.15, .60), (.27, .66)), far=5., point=None, sword=True):
    """You two at the panel's lower edge, seen from behind, looking at what lies before you. where: the places of your heads."""
    eye, turn = s.cam.matrix_world.translation.copy(), s.cam.matrix_world.to_3x3()
    ahead = turn @ V((0, 0, -1))
    wide = np.tan(s.cam.data.angle_x / 2)
    out = []
    for i, (x, y) in enumerate(where):
        u, v = p.on((x, y))
        head = eye + turn @ V(((u * 2 - 1) * wide * far, (1 - v * 2) * wide * far * p.h / p.w, -far))
        g = guard(s, bool(i), sword=False).clip("Guard_Idle")
        g.at(0, 0, 0, yaw=np.degrees(np.arctan2(-ahead.x, ahead.y)) + (-14, 16)[i])
        g.at(*(head - g.spot("Head")), yaw=np.degrees(np.arctan2(-ahead.x, ahead.y)) + (-14, 16)[i])
        out.append(g)
    if point is not None:
        g = out[1]
        a = g.spot("upperarm_r")
        g.reach("_r", a + (V(point) - a).normalized() * .56, (.5, 0, -1)).fingers("_r", .1).palm("_r", (0, 1, .1), (0, 0, -1))
    return [slung(s, g) for g in out] if sword else out


def middle(o):
    """Where the middle of a posed part really is."""
    e = o.evaluated_get(bpy.context.evaluated_depsgraph_get())
    m = e.to_mesh()
    c = sum((o.matrix_world @ v.co for v in m.vertices), V()) / max(1, len(m.vertices))
    e.to_mesh_clear()
    return c


def friend_near(p, s, at, far=4.6, clip="HangLamp", share=.5, turn=180., nod=0., pole=True):
    """The Lantern Keeper at the panel's lower edge. at: the place of his head; turn: 180 looks at us, 0 the way we look."""
    eye, m = s.cam.matrix_world.translation.copy(), s.cam.matrix_world.to_3x3()
    ahead, wide = m @ V((0, 0, -1)), np.tan(s.cam.data.angle_x / 2)
    u, v = p.on(at)
    head = eye + m @ V(((u * 2 - 1) * wide * far, (1 - v * 2) * wide * far * p.h / p.w, -far))
    f = friend(s, lantern=pole).clip(clip, share=share)
    yaw = np.degrees(np.arctan2(-ahead.x, ahead.y)) + turn
    f.at(0, 0, 0, yaw=yaw).nod(nod)
    return f.at(*(head - f.spot("Head")), yaw=yaw)


def under(p, s, at):
    """The place on the land behind a point of the panel."""
    eye, m, wide = s.cam.matrix_world.translation.copy(), s.cam.matrix_world.to_3x3(), np.tan(s.cam.data.angle_x / 2)
    u, v = p.on(at)
    way, g, q = (m @ V(((u * 2 - 1) * wide, (1 - v * 2) * wide * p.h / p.w, -1))).normalized(), bpy.context.evaluated_depsgraph_get(), eye
    for _ in range(20):
        hit, spot, _, _, o, _ = s.scene.ray_cast(g, q, way)
        if not hit:
            break
        if not o.original.hide_render and not any(k in o.name for k in ("Sky", "Cloud", "Mist", "Glow")):
            return spot
        q = spot + way * .02
    raise ValueError(f"nothing under {at}")


def friend_on(p, s, at, clip="Walk", share=.5, turn=180., size=1.):
    """The same on the land itself, his feet where the panel shows `at`."""
    ahead = s.cam.matrix_world.to_3x3() @ V((0, 0, -1))
    return friend(s).clip(clip, share=share).at(*under(p, s, at), yaw=np.degrees(np.arctan2(-ahead.x, ahead.y)) + turn, size=size)


def warmly(p, s, f, come=(0, 0, 1.03), land=True, strength=1.):
    """He, and the light he brings: always gold, always the same, wherever he turns up."""
    lamp, small = (middle(next(o for o in f.meshes if o.name.startswith(n))) for n in ("LK_Lantern", "LK_SmallLamp"))
    k = f.root.matrix_world.to_scale().x
    ahead = (s.cam.matrix_world.translation - lamp).normalized()
    for q, power in ((lamp, 60), (f.spot("chest") + ahead * .7 * k, 26)):
        s.lamp(q + ahead * .35 * k, "ffc060", power * k * k * strength, .12, shadow=False)
    p.people([f], lambda a: ink.grade(a, expose=1.06, sat=1.08), come=come, land=land)
    far = (s.cam.matrix_world.translation - lamp).length / k
    wide = 1 / far
    p.glow("ffb94a", (lamp, .62 * wide, .62), (lamp, .20 * wide, .85), alpha=(.35, 1), come=come)
    p.glow("ffcf70", (small, .16 * wide, .6), (f.spot("heart"), .11 * wide, .7), alpha=(.5, 1), come=come)
    return f


def poster(s, at, yaw=0., size=1., cloth="8e2230"):
    """Your mask painted on a hanging cloth: hood, pale face, two slits, the crack."""
    parts = [("cloth", cloth, [(-.62, 1.0), (.62, 1.0), (.62, -.86), (.42, -1.02), (.18, -.86), (0, -1.02), (-.22, -.86), (-.44, -1.02), (-.62, -.86)], 0),
             ("hood", "2b1a26", [(np.sin(a) * .46, .06 + np.cos(a) * .62) for a in np.linspace(0, 6.283, 25)[:-1]], .006),
             ("face", "efe6d8", [(-.27, .32), (-.14, .44), (.14, .44), (.27, .32), (.28, .02), (.15, -.30), (0, -.42), (-.15, -.30), (-.28, .02)], .012),
             ("eye", "1a1018", [(-.22, .09), (-.06, .02), (-.07, -.05), (-.20, .0)], .018), ("eye", "1a1018", [(.22, .09), (.06, .02), (.07, -.05), (.20, .0)], .018),
             ("crack", "1a1018", [(.02, .44), (.05, .44), (.00, .26), (.06, .12), (.01, .10), (-.04, .27)], .018)]
    out = []
    for name, colour, line, near in parts:
        o = sheet(s, name, colour, [(x * size, -near * size, z * size) for x, z in line])
        o.matrix_world = Matrix.Translation(V(at)) @ Matrix.Rotation(np.radians(yaw), 4, "Z")
        out.append(o)
    bpy.context.view_layer.update()
    return out


def the_map(stage):
    """The king's map as it was left on his table. The crown so far stands on it; its newest point shines and draws the way on."""
    k = next(i for i, r in enumerate(ROAD) if r[0] == stage)
    where = lambda n: V((*(PLACES[n] if isinstance(n, str) else n), .012))

    def bend(a, b, out=.10):
        a, b = where(a), where(b)
        side = V((-(b - a).y, (b - a).x, 0))
        if side.dot((a + b) / 2) < 0:
            side = -side
        return [a.lerp(b, t) + side * out * 4 * t * (1 - t) * .5 for t in np.linspace(0, 1, 11)]

    def make(p, s):
        p.eye(s, (.24, -1.52, 1.18), (.24, -.07, 0), 64)
        s.sun(2.2, "ffe2b8", -46, 48)
        s.air("a58fd0", .75)
        m = s.cast("Map")
        m.show("Map_Sheet", *(f"Map_{n}" for n in ("Coast", "Pans", "Wood", "March", "Pass", "Forge", "Fen", "Capital")), *(f"Map_{n}_{i + 1}" for i in range(3) for n in ("Tangle", "Stain")), "Map_X")
        pieces = ROAD[k][3]
        c = crown(s, pieces=pieces).at(1.02, .02, .035, size=1.35, yaw=-10)
        p.back([m, c], bg="2c1b26", come=(0, 0, 1.05))
        p.people([m], come=(0, 0, 1.05), outer=1.5, inner=.8)
        p.glow("8f45ff", ((.02, -.40, .02), .20, .30))
        p.glow("ffb060", ((-.75, .55, .1), .30, .30), ((.85, .50, .1), .24, .22))
        for _, a, b, _n in ROAD[:k]:
            p.trail(bend(a, b), "e0a54a", .0030, comet=False, strength=.5)
        p.people([c], come=(.03, 0, 1.), after=golden, outer=1.6)
        new = next(o for o in c.meshes if o.name.startswith(f"Crown_{pieces}"))
        tip = new.matrix_world @ (sum((V(v) for v in new.bound_box), V()) / 8 + V((0, 0, .05)))
        a, b = where(ROAD[k][1]), where(ROAD[k][2])
        p.glow("fff0c0", (tip, .055, .9), when=(.08, .20))
        p.trail([tip.lerp(a, t) + V((0, 0, .85 * t * (1 - t))) for t in np.linspace(0, 1, 12)], GOLD, .0030, steps=3, when=(.18, .38), strength=.8)
        p.glow("ffd890", (a, .035, .8), when=(.34, .40))
        p.trail(bend(ROAD[k][1], ROAD[k][2]), "ffce5c", .0062, steps=4, when=(.40, .72))
        p.glow("ffc24a", (b, .13, .50), when=(.70, .82))
        there = s.cast("Map").show(f"Map_{ROAD[k][2]}")     # the place itself stands before its light, and grows to meet it
        there.at(*(b * -.16 + V((0, 0, .002))), size=1.16)
        p.people([there], lambda a: ink.grade(a, expose=1.08, sat=1.15), come=(0, 0, 1.05), land=False, outer=1.7, when=(.72, .84))
    return make


for stage_, *_ in ROAD:
    scene(stage_, "map")(the_map(stage_))


# ---- to the coast -------------------------------------------------------------------------------------------------------
@scene("WarFront", "land", "Front")
def the_coast(p, s):
    p.eye(s, (-3.4, -249, 8.6), (-13.5, -330, 6.2), 64)
    lit(s, "Front", 66, 36, 1.1)
    p.back(sky=sky(p, "fff0dc", "6f9fe6", "ffffff", .85, .62, 6))
    p.glow(GOLD, ((-14, -330, 13), .15, .5), alpha=(.1, 1))
    p.people(from_behind(p, s, ((.93, .64), (.83, .72)), point=(-14, -330, 8)), land=False, come=(.02, -.02, 1.04))
    warmly(p, s, friend_near(p, s, (.19, .47), 4.9, "Greet", .5, 205, -12), come=(-.02, -.02, 1.04), land=False)
    p.drift("petal", 16, "ffffff", .006, 4)


@scene("WarFront", "waits", "Front")
def the_lady(p, s):
    x, y = -14., -316.
    z = s.ground(x, y)
    p.eye(s, (x + .5, y + 4.6, z + 1.15), (x, y, z + 1.45), 40)
    lit(s, "Front", 60, 34, 1.05)
    l = stand(s, s.cast("Lady").clip("Guard", share=.5), x, y)
    l.look((x + .5, y + 4.6, 0), 8)
    men = [stand(s, s.cast("Tide", tint=("5f8fd8", .5, "MULTIPLY")).clip("Watch", share=.5), x + dx, y - 2. - dy, yaw=6 * dx) for dx, dy in ((-2.6, .3), (-1.35, 1.0), (1.7, .8), (2.9, .2))]
    cloth = poster(s, (x - 1.15, y - 1.5, z + 2.45), 188, .72)
    at = l.spot("Head") + V((0, .10, .52)) if l.has("Head") else V((x, y + .1, z + 2.05))
    c = shard(s, 2, at, 2.2, 0)
    p.back([l, *men, *cloth], sky=sky(p, "ffe2c0", "7f97dc", "fff0e4", .8, .7, 9))
    p.people([*men, *cloth], come=(.01, 0, 1.03))
    p.people([l], come=(0, 0, 1.05))
    shine(p, [c], at, .08)


# ---- to the pans --------------------------------------------------------------------------------------------------------
@scene("SaltPans", "won", "Coast")
def lady_gives(p, s):
    x, y = -24.5, -430.
    z = s.ground(x, y)
    p.eye(s, (x + 3.6, y + 3.6, z + 1.35), (x + .1, y - .3, z + 1.05), 45)
    lit(s, "Coast", 60, 36, 1.05)
    l = stand(s, s.cast("Lady").clip("Disarm", share=1.), x - 1.0, y)
    l.look((x + .8, y, 0))
    g = stand(s, guard(s, sword=False).clip("Guard_Idle"), x + .95, y + .25)
    slung(s, g.look((x - 1.0, y, 0)).bow(14).nod(8))
    b = stand(s, guard(s, True).clip("Guard_Idle"), x + 1.55, y - .9)
    b.look((x - 1.0, y, 0))
    at = V((x - .02, y + .22, z + 1.20))
    goal = at - V((.10, 0, .16))                            # she has other bones than the rest: her free hand goes to it in two steps
    for _ in range(6):
        for bone in ("Lower-1", "Upper-1"):
            here = l.spot(bone)
            l._spin(bone, (l.spot("Hand-1") - here).rotation_difference(goal - here).to_matrix())
    g.reach("_l", at + V((.20, 0, -.14)), (-.4, 0, -1)).fingers("_l", .15).palm("_l", (0, 1, .1), (0, 0, 1))
    c = shard(s, 2, at, 2.4)
    p.back([l, g, b], sky=sky(p, "fff0dc", "79a4e6", "ffffff", .8, .62, 6))
    p.people([l, g, b], come=(0, 0, 1.03))
    shine(p, [c], at)


@scene("SaltPans", "land", "Pans")
def the_pans(p, s):
    p.eye(s, (6, -46, 13), (-12, -96, 5), 58)
    lit(s, "Pans", 62, 34, 1.08)
    p.back()
    p.glow(GOLD, ((-6, -140, 14), .16, .55), alpha=(.1, 1))
    p.people(from_behind(p, s, ((.80, .58), (.68, .66)), point=(-6, -140, 14)), land=False, come=(.02, -.02, 1.04))
    warmly(p, s, friend_near(p, s, (.20, .56), 4.9, "Walk", .3, 118, -8), come=(-.02, -.01, 1.03), land=False)
    p.drift("petal", 24, "f0c8ff", .006, 4)


# ---- to the wood --------------------------------------------------------------------------------------------------------
@scene("Greenwood", "land", "Wood")
def the_wood(p, s):
    p.eye(s, (12.8, 18, 13.4), (0, -20, 9.6), 58)
    lit(s, "Wood", 55, 40, 1.08)
    p.back(sky=sky(p, "f4f0c0", "b8d2b4", "f8f8dc", .6, .7, 4))
    p.glow(GOLD, ((-6, -60, 16), .17, .5), alpha=(.1, 1))
    p.glow("fff0b0", ((.45, .05), .30, .28))
    p.people(from_behind(p, s, ((.84, .58), (.73, .66)), point=(-6, -60, 16)), land=False, come=(.02, -.02, 1.04))
    warmly(p, s, friend_near(p, s, (.19, .58), 4.8, "KneelHold", .5, 215, -14, pole=False), come=(-.02, -.02, 1.04), land=False)
    p.drift("mote", 40, "fff2b0", .004, 4, add=True)


# ---- to the mountains ---------------------------------------------------------------------------------------------------
@scene("Highmarch", "land", "March")
def the_march(p, s):
    p.eye(s, (40, -18, 29), (-14, -100, 25), 52)
    lit(s, "March", 62, 30, 1.05)
    p.back()
    p.glow(GOLD, ((-30, -150, 50), .20, .5), alpha=(.1, 1))
    p.people(from_behind(p, s, ((.14, .60), (.26, .67)), point=(-30, -150, 50)), land=False, come=(-.02, -.02, 1.04))
    warmly(p, s, friend_near(p, s, (.84, .50), 5.0, "Greet", .5, 150, -12), come=(.02, -.02, 1.04), land=False)
    p.drift("mote", 60, "ffffff", .005, 4)


@scene("Highmarch", "waits", "March")
def the_gate(p, s):
    x, y = -32., -142.
    z = s.ground(x, y)
    p.eye(s, (x, y + 11, z + 1.2), (x, y - 6, z + 3.2), 48)
    lit(s, "March", 30, 36, .95)
    men = [stand(s, s.cast("Wayguard").clip("Idle", share=.5), x + dx, y + 3.4, yaw=-8 * dx) for dx in (-1.5, 1.5)]
    p.back(men)
    p.people(men, come=(0, 0, 1.05))
    p.glow(GOLD, ((x, y - 10, z + 9.5), .22, .45), alpha=(.1, 1))
    p.drift("mote", 50, "ffffff", .006, 6)


# ---- through the keep to the pass ---------------------------------------------------------------------------------------
@scene("BuriedPass", "won", "March")
def the_gate_opens(p, s):
    x, y = -32., -142.
    z = s.ground(x, y)
    p.eye(s, (x + .4, y + 9.5, z + 1.7), (x, y - 6, z + 2.8), 46)
    lit(s, "March", 30, 36, .8)
    d = y - 10.1                                            # the gate stands open: light where its boards were, and its two wings turned out
    sheet(s, "Light", "fff0c0", [(x - 1.9, d, z), (x + 1.9, d, z), (x + 1.9, d, z + 7.4), (x - 1.9, d, z + 7.4)], 1.6)
    for k in (-1, 1):
        sheet(s, "Wing", "8a5a2c", [(x + 1.95 * k, d + .1, z), (x + 2.45 * k, d + 1.9, z), (x + 2.45 * k, d + 1.9, z + 7.2), (x + 1.95 * k, d + .1, z + 7.2)])
    men = [stand(s, s.cast("Wayguard").clip("Stagger_Heavy", share=.6), x + dx, y + 1.0, yaw=dx * 30) for dx in (-2.7,)]
    g = stand(s, guard(s).clip("Guard_Idle"), x - .7, y + 3.0, yaw=182)
    b = stand(s, guard(s, True).clip("Guard_Idle"), x + .75, y + 3.4, yaw=176)
    p.back([g, b, *men])
    p.glow("ffdc8a", ((x, y - 8.5, z + 3.0), .24, .9), ((x, y - 8.5, z + 2.4), .10, .8), alpha=(.15, 1))
    p.people([g, b, *men], come=(0, 0, 1.05))


@scene("BuriedPass", "land", "Pass")
def the_pass(p, s):
    p.eye(s, (6, -34, 11.5), (-18, -112, 13.5), 54)
    s.without("BP_Glow")
    lit(s, "Pass", 58, 30, 1.05)
    p.back()
    p.glow(GOLD, ((-30, -136, 24), .17, .5), alpha=(.1, 1))
    p.people(from_behind(p, s, ((.86, .58), (.74, .66)), point=(-30, -136, 24)), land=False, come=(.02, -.02, 1.04))
    warmly(p, s, friend_on(p, s, (.42, .88), "Walk", .3, 22, 2.4), come=(0, -.01, 1.03), strength=1.4)
    p.drift("mote", 80, "ffffff", .006, 4, come=(.10, -.06, 1.12))


@scene("BuriedPass", "waits", "Pass")
def the_ram(p, s):
    x, y = -30., -136.
    z = s.ground(x, y)
    p.eye(s, (x + 1.4, y + 5.2, z + .9), (x, y, z + 1.25), 44)
    lit(s, "Pass", 50, 30, .95)
    r = stand(s, s.cast("Ram").clip("Stamp", share=.4), x, y)
    r.look((x + 1.6, y + 6, 0), 26)
    at = V((x - .30, y + .8, z + 2.02))
    c = shard(s, 5, at, 3.2)
    p.back([r])
    p.people([r], come=(0, 0, 1.06))
    shine(p, [c], at, .09)
    p.drift("mote", 80, "ffffff", .008, 6, come=(.10, -.06, 1.12))


# ---- to the forge -------------------------------------------------------------------------------------------------------
@scene("Ashforge", "land", "Forge")
def the_forge(p, s):
    p.eye(s, (2, -22, 15.5), (-10, -92, 11), 56)
    s.without("AF_Glow")
    lit(s, "Forge", 60, 30, 1.05)
    p.back()
    p.glow("ff9a4a", ((-20, -110, 10), .30, .30))
    p.glow(GOLD, ((40, -114, 32), .16, .5), alpha=(.1, 1))
    p.people(from_behind(p, s, ((.84, .58), (.72, .66)), point=(20, -114, 30)), land=False, come=(.02, -.02, 1.04))
    warmly(p, s, friend_near(p, s, (.17, .52), 5.2, "LightLamp", .5, 200, -12), come=(-.02, -.02, 1.04), land=False)
    p.drift("mote", 40, "ffb060", .004, 4, add=True)


@scene("Ashforge", "waits", "Forge")
def the_pangolin(p, s):
    x, y = 40., -112.
    z = s.ground(x, y)
    p.eye(s, (x + 1.5, y + 5.6, z + 1.0), (x, y, z + 1.15), 42)
    s.without("AF_Glow")
    lit(s, "Forge", 50, 26, .85)
    f = stand(s, s.cast("Pangolin").clip("Uncurl", share=.4), x, y)
    f.look((x + 1.6, y + 6.6, 0), 30)
    s.lamp((x - 1.6, y - 2.6, z + .6), "ff7a30", 260, .4)
    at = V((x - .1, y + .2, z + 2.05))
    c = shard(s, 6, at, 3.2)
    p.back([f])
    p.glow("ff8a3a", ((x, y - 4, z + .8), .36, .55))
    p.people([f], come=(0, 0, 1.06))
    shine(p, [c], at, .09)
    p.drift("mote", 50, "ffb060", .006, 4, add=True)


# ---- to the lake --------------------------------------------------------------------------------------------------------
# ---- into the crossed-out valley ----------------------------------------------------------------------------------------
# ---- to the capital -----------------------------------------------------------------------------------------------------
@scene("OldCapital", "waits")
def the_last_point(p, s):
    p.eye(s, (0, -1.5, 1.45), (0, 0, 1.40), 40)
    s.look = look(edge=1., rim="ffd890")
    s.sun(1.6, "9fa8ff", -50, 40)
    s.air("5d58a8", .55)
    h = hood(s).at(.62, .62, 0, yaw=205)
    hand = V((-.02, -.02, 1.33))
    h.reach("_r", hand, (.4, -.2, -1)).palm("_r", (-.1, 1, .15), (0, -.1, 1)).fingers("_r", .28)
    at = h.spot("hand_r") + V((-.08, -.06, .25))
    c = shard(s, 9, at, 1.9, 4)
    s.lamp(at + V((0, -.12, .02)), "ffcf70", 9, .05)
    a = moon(p, sky(p, "4b3f8e", "15102e", "5a4a9c", .5, .9, 12), (.20, .24), .07)
    p.painting(skyline(p, a, 1.04, "231a48", 4, .30, 16), come=(0, 0, 1.06))
    p.people([h], come=(.02, 0, 1.05), outer=2.1)
    shine(p, [c], at, .16, .8)


# ---- animals to be seen as what they are, and the lands that were only speckle ------------------------------------------
@scene("SaltPans", "waits", "Pans")
def the_ray(p, s):
    """It banks over the water: both wings open, its tail behind it, the point on its brow."""
    p.eye(s, (-7.5, -89.5, 5.6), (-6.2, -112, 3.6), 45)
    lit(s, "Pans", 40, 38, 1.0)
    r = s.cast("Ray").at(-6.2, -109.5, 3.7, yaw=24, tip=-34, lean=-16)
    at = V((-6.2, -105.0, 7.4))
    c = shard(s, 3, at, 9.)
    p.back([r])
    p.people([r], come=(0, .05, .95))
    shine(p, [c], at, .08, come=(0, .04, .97))


@scene("Greenwood", "waits", "Wood")
def the_stag(p, s):
    """From the side, with the light behind it: its crown of bells against the bright wood."""
    x, y = -1., -18.
    z = s.ground(x, y)
    p.eye(s, (x + .4, y + 8.6, z + 1.5), (x, y, z + 2.15), 42)
    lit(s, "Wood", 30, 36, 1.05)
    d = stand(s, s.cast("Stag").clip("Peal", share=.5), x, y)
    d.look((x + 4.6, y + 3.4, 0))
    at = V((x - .25, y + .9, z + 3.66))
    c = shard(s, 4, at, 4.2)
    p.back([d], sky=sky(p, "f2edb8", "b8d2b4", "f8f8dc", .6, .7, 4), haze=("eef0cc", .92, 9, 26), far=16)
    p.glow("fff2b8", ((x, y - 4, z + 2.8), .46, .55))
    p.people([d], come=(0, 0, 1.05))
    shine(p, [c], at, .09)


@scene("Fenlight", "land", "Fen")
def the_town(p, s):
    """His town in the lake, and in the water before it the one that stands higher than its roofs."""
    p.eye(s, (12, 16, 11), (-8, -62, 4.5), 56)
    lit(s, "Fen", 62, 24, 1.05)
    h = s.cast("Heron").clip("Idle", share=.3).at(-.5, -27.0, .2, size=1.9)
    h.look((14, 10, 0), 32)
    at = V((.6, -25.0, 15.0))
    c = shard(s, 7, at, 11.)
    p.back([h])
    p.glow("ffc070", ((-10, -60, 5), .32, .28))
    p.people([h], come=(-.01, 0, 1.02))
    shine(p, [c], at, .07, .7)
    p.people(from_behind(p, s, ((.88, .56), (.77, .64)), point=(-1, -27, 9)), land=False, come=(.02, -.02, 1.04))
    p.drift("mote", 50, "ffe08a", .005, 4, add=True)


@scene("Fenlight", "waits")
def the_empty_place(p, s):
    """At home: a lamp for everybody who was lost. Before the only place without one he takes nothing in hand."""
    from memories import lamps_wall
    p.eye(s, (.0, -3.1, 1.58), (.0, 0, 1.52), 50)
    s.air("6a5a9c", .55)
    s.sun(1.0, "ffcf9c", -40, 40)
    wall, lamps, spots, empty, ring = lamps_wall(s, 2, 5.2)
    f = friend(s).clip("Greet", share=.5).at(.72, .0, 0, yaw=142)
    f.nod(-6, 0)
    s.lamp(empty + V((.25, -.5, .3)), "ffd8a0", 6, .1)
    p.painting(np.ones((p.h, p.w, 3), np.float32) * ink.rgb("2c1c30"), come=(0, 0, 1.))
    p.people([*wall, *ring], land=False, come=(0, 0, 1.04), outer=1.1)
    p.people(lamps, lambda q: ink.grade(q, expose=1.12), land=False, come=(0, 0, 1.04), outer=1.3)
    p.glow("ffb850", *spots, alpha=(.6, 1))
    p.glow("cdb8ff", (empty + V((0, 0, .18)), .10, .55), alpha=(0, 1))
    warmly(p, s, f, come=(.02, 0, 1.06), land=False, strength=.35)


@scene("LostValley", "land", "Valley")
def the_valley(p, s):
    """The bridge, and at its end the arch. On the way there only his lamp; he himself is nowhere."""
    from memories import his_lantern
    p.eye(s, (32, -14, 33), (2, -112, 7), 54)
    lit(s, "Valley", 60, 30, 1.05)
    p.back(haze=("c8b2e8", .84, 60, 120), after=lambda a: ink.grade(a, contrast=1.42, sat=1.3, expose=.86), brush=6.)
    p.glow("9a4dff", ((0, -120, 2), .34, .30))
    p.glow(GOLD, ((-4, -204, 34), .15, .5), alpha=(.1, 1))
    pair = from_behind(p, s, ((.14, .58), (.26, .66)), point=(-4, -204, 34))
    p.people(pair, land=False, come=(-.02, -.02, 1.04))
    eye, m, wide = s.cam.matrix_world.translation.copy(), s.cam.matrix_world.to_3x3(), np.tan(s.cam.data.angle_x / 2)
    u, v = p.on((.84, .80))
    at = eye + m @ V(((u * 2 - 1) * wide * 3.4, (1 - v * 2) * wide * 3.4 * p.h / p.w, -3.4))
    lamp = his_lantern(s, at, 1.5)
    post = stick(s, [at - V((0, 0, .32)), at - V((0, 0, 1.6))], .24, "8a7f98", r1=.34)
    s.lamp(at + (eye - at).normalized() * .5, "ffc060", 12, .1, shadow=False)
    p.people([post, lamp], land=False, come=(.02, -.02, 1.04), outer=1.9)
    p.glow("ffc060", (at, .15, .7), (at, .045, .9), alpha=(.4, 1))
    p.drift("petal", 34, "ffc6e8", .008, 4)


@scene("LostValley", "waits", "Valley")
def the_lost_one(p, s):
    """The one whom all this is about, large and as they were; and the two who will not let anybody near."""
    x, y = -4., -204.
    z = s.ground(x, y)
    p.eye(s, (x + .4, y + 5.2, z + 1.15), (x, y, z + 1.28), 46)
    lit(s, "Valley", 40, 28, 1.0)
    k = stand(s, lost(s), x + .02, y + .45)
    k.look((x + .4, y + 7.6, 0), -4)
    faced(s, k, "calm")
    a = stand(s, s.cast("Dawn").clip("Lie", share=1.), x - 1.75, y + .5)
    b = stand(s, s.cast("Dusk").clip("Stare", share=.5), x + 1.75, y - .2)
    a.look((x + .8, y + 7.6, 0), -34), b.look((x, y + 7.6, 0), 34)
    at = V((x + .0, y + .2, z + 2.22))
    c = shard(s, 8, at, 2.9)
    p.back([k, a, b], after=lambda q: ink.grade(q, expose=.92))
    p.glow("e8d8ff", (k.spot("chest"), .22, .55), alpha=(.2, 1))
    p.people([a, b], come=(0, 0, 1.03))
    p.people([k], lambda q: ink.grade(q, expose=1.12, tint="f4e8ff"), come=(0, 0, 1.06), alpha=(.35, .94))
    shine(p, [c], at, .10)
    p.drift("petal", 26, "ffc6e8", .010, 4)


@scene("OldCapital", "land", "Capital")
def the_capital(p, s):
    """Out of the haze only the isle with the throne, and the light on it."""
    p.eye(s, (4, 40, 32), (0, -60, 24), 56)
    lit(s, "Capital", 60, 30, .95)
    p.back(haze=("b9a0e2", .92, 90, 120), after=lambda a: ink.grade(a, contrast=1.36, sat=1.2, expose=.88), brush=6.)
    p.glow(GOLD, ((0, -225, 40), .18, .5), alpha=(.1, 1))
    p.people(from_behind(p, s, ((.14, .58), (.26, .66)), point=(0, -200, 60)), land=False, come=(-.02, -.02, 1.04))
    p.drift("splinter", 26, "d7b6ff", .008, 4)
