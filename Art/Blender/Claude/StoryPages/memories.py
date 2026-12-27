"""
What the points of the crown remember. Every point that is won gives one picture back: eight of them, one after the other, tell who was lost,
who begged, who shut the gate, who came at night for the sword. They have no frame and no colours but the violet of the past; only the lamps
keep their own, and a little of your cloaks. The lost one is an echo here like those in the game, violet and to be seen through, with only a
breath of the red coat left: he does not live any more. The face under the hood stays dark until LastWatch.
"""
import numpy as np

import inkkit as ink
from book import PAPER
from faces import bare
from inkkit import F, smooth
from journey import shard
from opening import chamber, kite_in, spread_map
from scenes import crown, faced, GOLD, golden, hood, friend, king, lit, look, lost, MOON, put_on, scene, sheet, slung, stick, thorns, turned, V

LIT = lambda a: ink.grade(a, expose=1.10, sat=1.05)


def remembered_as(a):
    """What is only remembered: violet, without its colours."""
    return ink.grade(a, expose=1.12, sat=.30, contrast=1.22, tint="b58cff", dark="24104c", light="efdcff", tone=.55)


def as_an_echo(p, a, come):
    """The lost one, as the world remembers him. To be called when he stands as he should and his face is drawn."""
    a.paint(ghost="9f6cf5")
    p.people([a], lambda q: ink.grade(q, expose=1.12, sat=1.05, contrast=1.05, tint="dcc4ff"), come=come, alpha=(.35, .80), outer=1.5)
    p.glow("c79bff", (a.spot("chest"), .17, .38), alpha=(.2, 1), come=come)


def veil(p, seed=1, wide=.135):
    """The past has no edge of its own: it goes out like breath on glass, into the paper of the page."""
    from scenes import clouds
    y, x = np.mgrid[0:p.h, 0:p.w].astype(F)
    x, y = ((x / p.w - .5) * p.rest + .5), ((y / p.h - .5) * p.rest + .5)
    x0, y0, x1, y1 = p.box
    # (box and shape count from the bottom of the page)
    X, Y = (x0 + x * (x1 - x0)) * 1920, (y1 - y * (y1 - y0)) * 1080
    d, c = np.full(X.shape, 1e6, F), [(a * 1920, b * 1080) for a, b in p.shape]
    for (ax, ay), (bx, by) in zip(c, c[1:] + c[:1]):
        d = np.minimum(d, ((bx - ax) * (Y - ay) - (by - ay) * (X - ax)) / np.hypot(bx - ax, by - ay))
    d = d / ((y1 - y0) * 1080) + (clouds(p.w, p.h, seed, .22) - .5) * wide * .9
    a = 1 - smooth(d, .012, wide)
    mist = smooth(d, wide * 2.4, wide * .5) * .50 * (1 - a)
    k = np.clip(a + mist, 1e-3, 1)[..., None]
    out = (ink.rgb(PAPER) * a[..., None] + ink.rgb("4a2a92") * mist[..., None]) / k
    # It comes with a breath of violet that clears, under the soft edge.
    m = clouds(p.w // 2, p.h // 2, seed + 5, .30)
    p.painting(np.dstack([np.ones(m.shape + (3,), F) * ink.rgb("8a5cf0"), np.clip(.55 + m * .6, 0, 1)]).astype(F), come=(0, 0, 1.), alpha=(.95, 0))
    p.painting(np.dstack([out, k]).astype(F), come=(0, 0, 1.))
    return p


def token(p, s, n, at=(.095, .80), size=.22):
    """The point of the crown that shows it, large in the picture's corner."""
    eye, turn = s.cam.matrix_world.translation.copy(), s.cam.matrix_world.to_3x3()
    wide, far = np.tan(s.cam.data.angle_x / 2), 1.2
    u, v = p.on(at)
    spot = eye + turn @ V(((u * 2 - 1) * wide * far, (1 - v * 2) * wide * far * p.h / p.w, -far))
    high = 2 * wide * far * p.h / p.w / p.rest
    c = shard(s, n, spot, size * 2 * high / .30, 9)
    s.lamp(eye + turn @ V((0, .1, -.3)), "ffe2b0", 1.5 * far, .1, shadow=False)
    p.glow(GOLD, (at, .13, .62), alpha=(.3, 1))
    p.people([c], golden, land=False, come=(-.02, -.03, 1.05), outer=1.8)
    p.glow("b98cff", (at, .05, .35), alpha=(0, 1))
    return p


def small_lamp(s, at, size=2.6, cord=False):
    """The smallest lamp there is, by itself: first a gift, later on his breast."""
    import bmesh
    f = s.cast("Hood").show("Hood_Lamp")
    f.at(*(V(at) - V((0, .205, 1.367)) * size), size=size)
    if not cord:
        for o in f.meshes:
            if not o.hide_render:
                o.data, b = o.data.copy(), bmesh.new()
                b.from_mesh(o.data)
                bmesh.ops.delete(b, geom=[v for v in b.verts if (o.matrix_world @ v.co).z > V(at).z + .055 * size], context="VERTS")
                b.to_mesh(o.data)
                b.free()
    return f


def his_lantern(s, at, size=1., out=False):
    """The lantern from the Keeper's pole, by itself. out: it burns no more."""
    from journey import middle
    f = s.cast("Keeper").clip("Idle").show("LK_Lantern")
    if out:
        f.paint(tint=("4a4468", 1., "MULTIPLY"), only=("lantern",))
    f.at(0, 0, 0, size=size)
    return f.at(*(V(at) - middle(next(o for o in f.meshes if o.name.startswith("LK_Lantern")))), size=size)


# ---- 1, the hare's: the three of you -------------------------------------------------------------------------------------
@scene("WarFront", "memory", "Valley")
def three_friends(p, s):
    x, y, z = -8.2, -31.2, s.ground(-8.2, -31.2)
    p.eye(s, (x - .55, y + 3.05, z + 1.50), (x + .05, y, z + 1.32), 47)
    lit(s, "Valley", -24, 30, 1.1)
    s.without("LV_Glow", "LV_Kite")
    a = lost(s).at(x, y, z).look((x - .5, y + 3, 0), 4).nod(-2, 0, 6)
    a.reach("_l", V((x - .24, y + .30, z + 1.06)), (-.6, -.2, -1)).fingers("_l", .7)
    a.reach("_r", V((x + .22, y + .30, z + 1.04)), (.6, -.2, -1)).fingers("_r", .7)
    faced(s, a, "glad")
    kite = kite_in(s, (x - .02, y + .36, z + .98), .22)
    them = []
    for i, k in enumerate((-1, 1)):
        g = bare(s, bool(i), "glad").clip("Guard_Idle").at(x + .60 * k, y - .20, z)          # they had faces then
        g.look((x + .15 * k, y + 2.6, 0)).nod(-3, 14 * k, -9 * k)
        side = "_r" if k < 0 else "_l"
        g.reach(side, a.spot("arm" + ("_l" if k < 0 else "_r")) + V((.06 * k, -.04, .10)), (.5 * -k, -1, -.4)).palm(side, (-k, .3, -.2), (0, 0, -1), own=False).fingers(side, .3)
        them.append(slung(s, g))
    p.back([a, *them, *kite], remembered_as, come=(0, 0, 1.05))
    p.people(them, lambda q: ink.grade(q, expose=1.1, sat=.45, tint="d2b4ff"), come=(-.005, 0, 1.03))
    as_an_echo(p, a, (.005, 0, 1.03))
    p.people(kite, lambda q: ink.grade(q, expose=1.1, sat=.6, tint="d8bcff"), come=(.005, 0, 1.03), alpha=(.35, .88))
    p.glow("f4e4ff", (a.spot("head") + V((0, 0, .1)), .20, .28), alpha=(0, 1))
    p.drift("petal", 26, "e6ccff", .011, 3)
    token(p, s, 1), veil(p, 1)


# ---- 2, the lady's: a lamp for somebody ----------------------------------------------------------------------------------
@scene("SaltPans", "memory", "Valley")
def the_gift(p, s):
    """Who gives it one does not see: two old hands and their sleeves."""
    x, y, z = -8.2, -31.2, s.ground(-8.2, -31.2)
    p.eye(s, (x - .46, y + 3.25, z + 1.38), (x - .40, y, z + 1.40), 35)
    lit(s, "Valley", 120, 24, .45, .7)
    s.without("LV_Glow", "LV_Kite")
    at = V((x + .05, y + .28, z + 1.31))
    k = friend(s, lantern=False).hide("LK_SmallLamp", "LK_KindHat").at(x + .56, y - .02, z).look((x - .2, y + .75, 0)).nod(8, 4)
    a = lost(s).at(x - .60, y + .02, z).look((x + .3, y + .85, 0)).nod(6, -2)
    k.reach("_r", at + V((.03, .02, -.02)), (.3, 0, -1)).fingers("_r", .5)
    k.reach("_l", at + V((.12, .12, .16)), (-.4, .2, -1)).fingers("_l", .3)
    a.reach("_l", at + V((-.10, .02, -.12)), (-.3, 0, -1)).fingers("_l", .4)
    a.reach("_r", at + V((-.13, .12, -.10)), (.3, .1, -1)).fingers("_r", .4)
    faced(s, a, "glad")
    lamp = small_lamp(s, at, 2.9)
    s.lamp(at + V((0, .22, .04)), "ffc870", 26, .08)
    p.back([k, a, lamp], lambda q: ink.grade(remembered_as(q), expose=.80), come=(0, 0, 1.05))
    p.people([k], lambda q: ink.grade(q, expose=1.05, sat=.75, tint="d8bcff"), come=(.01, 0, 1.03))
    as_an_echo(p, a, (-.01, 0, 1.03))
    p.people([lamp], LIT, come=(0, 0, 1.03), land=False)
    p.glow("ffc060", (at, .20, .62), (at, .06, .8), alpha=(.15, 1))
    token(p, s, 2, (.90, .80)), veil(p, 2)


# ---- 3, the ray's: the hand that slipped ---------------------------------------------------------------------------------
@scene("Greenwood", "memory", "Valley")
def the_hand(p, s):
    x, y, z = -8.2, -31.2, s.ground(-8.2, -31.2)
    p.eye(s, (x - .02, y + 3.7, z + 1.12), (x - .12, y, z + 1.16), 47)
    lit(s, "Valley", 110, 30, .6, .8)
    s.without("LV_Glow", "LV_Kite")
    gap = V((x - .08, y + .15, z + 1.36))
    a = lost(s).at(x - 1.02, y - .10, z - .06, lean=16).look((x + 1.2, y + 1.2, 0), 8)
    a.at(x - 1.02, y - .10, z - .06, yaw=np.degrees(np.arctan2(-2.2, 1.6)), lean=-12)
    a.reach("_l", gap + V((-.16, 0, -.02)), (-.2, 0, -1)).palm("_l", (.9, .1, .3), (0, 0, -1), own=False).fingers("_l", .10)
    a.nod(-4)
    faced(s, a, "fear")
    g = bare(s, mood="shock").clip("Lunge", share=.5).at(x + 1.05, y - .05, z)
    g.look((x - 1.1, y, 0), -10).nod(-8)
    g.reach("_r", gap + V((.20, 0, .03)), (.2, 0, -1)).palm("_r", (-.9, .1, .1), (0, 0, -1), own=False).fingers("_r", .10)
    slung(s, g)
    b = slung(s, bare(s, True, "shock").clip("Jog_Fwd_Loop", share=.3).at(x + 2.0, y - 1.5, z).look((x - 1.1, y - .2, 0)))
    hold = []
    for i in range(6):
        w = np.linspace(1.05 * i, 1.05 * i + 4.4, 7)
        hold += thorns(s, [(x - 1.10 + np.cos(q) * r, y - .12 + np.sin(q) * r * .8, z + h) for q, r, h in zip(w, (1.9, 1.0, .46, .34, .30, .27, .24), (-.2, .30, .30, .50, .72, .92 + .05 * i, 1.02 + .05 * i))], .085, 60 + i)
    back = thorns(s, [(x - 3.8, y - 3, z), (x - 3.0, y - 2.4, z + 2.6), (x - 1.4, y - 2.0, z + 3.0), (x + .2, y - 1.9, z + 2.4)], .30, 71) + thorns(s, [(x - 4.6, y - 1.2, z), (x - 3.0, y - 1.4, z + 1.9), (x - 1.9, y - 1.2, z + 2.2), (x - 1.2, y - .8, z + 1.7)], .22, 72)
    p.back([a, g, b, *hold, *back], lambda q: ink.grade(remembered_as(q), expose=.72), come=(0, 0, 1.05))
    p.glow("9a4dff", ((x - 1.3, y - 1.6, z + 1.4), .32, .70), alpha=(.2, 1))
    p.people(back, lambda q: ink.grade(q, expose=.85), come=(-.02, 0, 1.02))
    p.people([b, g], lambda q: ink.grade(q, expose=1.05, sat=.5, tint="d2b4ff"), come=(-.035, 0, 1.03))
    as_an_echo(p, a, (.035, 0, 1.03))
    p.people(hold, land=False, come=(.03, -.02, 1.04), when=(.05, .55))
    p.glow("fff0ff", (gap, .07, .60), alpha=(1, .35))
    p.drift("splinter", 40, "d7a6ff", .013, 5, come=(.08, -.02, 1.05))
    token(p, s, 3, (.10, .20)), veil(p, 3)


# ---- 4, the stag's: nobody listens ---------------------------------------------------------------------------------------
@scene("Highmarch", "memory", "Room")
def the_plea(p, s):
    from reign import on_table, tide_of, weak_ring
    p.eye(s, (.05, -.45, 1.62), (.0, 3.4, 1.18), 47)
    chamber(s, "Sky_Dusk", moon=1.2, fire=.8)
    s.lamp((.2, .5, 2.4), "ffd0a0", 70, .3)
    m = spread_map(s, 1)                                    # as on the day itself (opening.given)
    violet = tide_of(s, 2.75, .55, on_table)
    k, c = king(s)
    k.at(.96, 3.75, 0, yaw=-32).nod(16, -10)                # he has turned to the window
    k.reach("_r", k.spot("pelvis") + V((.02, -.30, .10)), (.8, -.6, -.2)).reach("_l", k.spot("pelvis") + V((-.05, -.32, .06)), (-.8, -.6, -.2))
    put_on(k, c)
    f = friend(s, lantern=False).at(-.62, 3.12, .02).look((.9, 3.5, 0), -36).bow(12).nod(-8, -14)
    f.reach("_l", V((-.16, 2.32, 1.02)), (-.5, -.3, -.6)).palm("_l", (.4, -.8, -.1), (0, 0, -1), own=False).fingers("_l", .1)
    f.reach("_r", f.spot("chest") + V((.50, .06, .12)), (.3, -.2, -1)).palm("_r", (.8, .1, .4), (0, 0, 1), own=False).fingers("_r", .12)
    p.back([k, c, f, m, *violet], remembered_as, come=(0, 0, 1.05))
    p.people([k], lambda q: ink.grade(remembered_as(q), expose=.92), come=(.03, 0, 1.03))
    p.people([c], lambda q: ink.grade(q, expose=1.1, sat=.8), come=(.03, 0, 1.03))
    p.people([f, m, *violet], lambda q: ink.grade(q, expose=1.0, sat=.62, contrast=1.1, tint="d2b0ff"), come=(-.012, 0, 1.03))
    for i in (1, 2):
        p.people([s.cast("Map").show(f"Map_X{i}").at(0, 2.02, .925, size=1.22)], come=(-.012, 0, 1.03))
    p.painting(weak_ring(p), come=(-.012, 0, 1.03))
    p.glow("8f45ff", ((0, 1.53, 1.0), .20, .42))
    p.glow("ffcf70", (f.spot("heart"), .045, .55))
    token(p, s, 4, (.09, .22), .20), veil(p, 4)


# ---- 5, the ram's: the gate ----------------------------------------------------------------------------------------------
def wing(s, hinge, end, tall=2.7, seed=0):
    """Half a gate of pointed posts between two places."""
    a, b, q = V(hinge), V(end), np.random.default_rng(seed)
    out, n = [], max(3, round((b - a).length / .30))
    for i in range(n):
        o = a.lerp(b, (i + .5) / n)
        h = tall + q.uniform(-.08, .08)
        out += [stick(s, [o, o + V((0, 0, h))], .145, ("7a5a48", "6b4c3e", "836250")[i % 3]), stick(s, [o + V((0, 0, h)), o + V((0, 0, h + .34))], .145, "a07c60", r1=.012)]
    way = V((0, .16, 0))
    return out + [stick(s, [a + way + V((0, 0, h)), b + way + V((0, 0, h))], .07, "3c3040") for h in (.65, 1.95)]


@scene("Ashforge", "memory", "Valley")
def the_gate_shut(p, s):
    x, y, z = -8.2, -31.6, s.ground(-8.2, -31.6)
    p.eye(s, (x + .2, y + 5.0, z + 1.42), (x, y, z + 1.36), 48)
    lit(s, "Valley", 40, 34, .85)
    s.without("LV_Glow", "LV_Kite")
    gate = wing(s, (x + 2.75, y, z), (x + .62, y + .55, z), 2.7, 1) + wing(s, (x - 2.75, y, z), (x - .62, y + .55, z), 2.7, 2)
    a = lost(s).at(x + .02, y - .55, z).look((x + .1, y + 3, 0))
    a.reach("_r", V((x + .34, y + .40, z + 1.40)), (.5, -.2, -1)).palm("_r", (.1, .7, .8), (0, 1, 0), own=False).fingers("_r", .08)
    a.reach("_l", V((x - .30, y + .36, z + 1.28)), (-.5, -.2, -1)).palm("_l", (-.1, .7, .8), (0, 1, 0), own=False).fingers("_l", .08)
    faced(s, a, "fear")
    folk = [s.cast("Baker").clip("Baker_Rest", share=.5).at(x + .62, y - 1.35, z).look((x, y + 4, 0)), s.cast("Washer").clip("Washer_Rest", share=.5).at(x - .58, y - 1.45, z).look((x, y + 4, 0)), s.cast("Miller").clip("Miller_Rest", share=.5).at(x + .05, y - 2.2, z).look((x, y + 4, 0))]
    men = []
    for k in (-1, 1):                                       # they lean on it with their shields
        f = s.cast("Gold", tint=("d08a38", .5, "MULTIPLY")).clip("Watch", share=.5).at(x + 1.42 * k, y + 1.15, z)
        men.append(f.look((x + 1.0 * k, y - 2, 0), 16 * k).bow(9))
    roots = thorns(s, [(x + 3, y - 5, z), (x + 2, y - 4.4, z + 3.4), (x - .5, y - 4.2, z + 3.6), (x - 2.4, y - 4.0, z + 2.2)], .34, 81)
    p.back([*gate, a, *folk, *men, *roots], lambda q: ink.grade(remembered_as(q), expose=.8), come=(0, 0, 1.05))
    p.people(roots, lambda q: ink.grade(q, expose=.85), come=(0, -.02, 1.03))
    p.glow("9a4dff", ((x, y - 2.5, z + 1.5), .26, .85), alpha=(.3, 1))
    p.people(folk, remembered_as, come=(0, 0, 1.03))
    as_an_echo(p, a, (0, 0, 1.035))
    p.people(gate[:len(gate) // 2], lambda q: ink.grade(remembered_as(q), expose=.80), come=(-.035, 0, 1.04))
    p.people(gate[len(gate) // 2:], lambda q: ink.grade(remembered_as(q), expose=.80), come=(.035, 0, 1.04))
    p.people(men, lambda q: ink.grade(q, expose=.86, sat=.5, tint="c8a4ff"), come=(0, 0, 1.05))
    token(p, s, 5, (.10, .80)), veil(p, 5)


# ---- 6, the pangolin's: by night -----------------------------------------------------------------------------------------
@scene("Fenlight", "memory", "Room")
def the_theft(p, s):
    p.eye(s, (-.25, -1.35, 2.25), (.02, 3.0, .98), 46)
    chamber(s, moon=1.1, fire=.0)
    s.without("Room_Table", "Room_Candles", "Room_Stands")
    s.look = MOON
    s.lamp((-1.6, 1.2, 2.6), "9fb4ff", 130, .4)
    s.lamp((.2, 4.2, 2.6), "b9c4ff", 170, .4)
    x, y = .06, 2.0
    rack = [stick(s, [V((-.95, y + .10, .52)), V((.95, y + .10, .52))], .045, "6b4a3a"), stick(s, [V((-.95, y + .10, 1.12)), V((.95, y + .10, 1.12))], .045, "6b4a3a")]
    rack += [stick(s, [V((k, y + .12, 0)), V((k, y + .12, 1.28))], .055, "7a5744") for k in (-.95, .95)]
    stay = turned(s.cast("Sword"), (-.46, y, 1.34), (.02, .05, -1), front=(0, -1, 0))
    goes = turned(s.cast("Sword"), (.30, y - .16, 1.52), (-.16, .10, -1), front=(0, -1, 0))
    h = hood(s).at(1.02, 1.95, 0).look((-.4, 1.6, 0)).bow(4)
    grip = V((.30, y - .16, 1.52)) - V((-.16, .10, -1)).normalized() * .07
    h.reach("_r", grip + V((.09, -.03, .0)), (.1, -.6, -1)).fingers("_r", .9).palm("_r", (-.9, -.1, .05), (0, 1, 0), own=False)
    beds, sleep = [], []
    for i, bx in enumerate((-1.25, .62)):                   # and you two sleep
        beds += [stick(s, [V((bx - .95, 3.75, .42)), V((bx + .95, 3.75, .42))], .36, "4a4468")]
        sleep.append(bare(s, bool(i), "asleep", hood=False).clip("Guard_Idle").at(bx - .85, 3.72, .86, yaw=-90, tip=86))
    p.back([*rack, stay, goes, h, *beds, *sleep], lambda q: ink.grade(remembered_as(q), expose=.92), come=(0, 0, 1.05))
    p.people([*beds, *sleep], lambda q: ink.grade(q, expose=1.35, sat=.75, tint="cdbcff"), come=(-.01, 0, 1.02))
    p.people([*rack, stay], lambda q: ink.grade(remembered_as(q), expose=1.15), come=(0, 0, 1.03))
    p.people([h, goes], lambda q: ink.grade(q, expose=1.25, sat=.75, tint="cdb4ff"), come=(-.03, 0, 1.04))
    p.glow("ffcf70", (h.spot("heart"), .05, .8), (h.spot("heart"), .16, .35), alpha=(.4, 1))
    token(p, s, 6, (.09, .82)), veil(p, 6)


def lamps_wall(s, gap=2, size=3.6):
    """His wall in Fenlight: a lamp for everybody who was lost, and one place, the gap-th in its row, without. -> wall, lamps, their lights, the place, its mark"""
    wall = [sheet(s, "Wall", "3a2c66", [(-4, 1.3, -1), (4, 1.3, -1), (4, 1.3, 4), (-4, 1.3, 4)])]
    lamps, spots, empty = [], [], None
    for j, z in enumerate((.72, 1.22, 1.72, 2.22)):
        wall += [stick(s, [V((-4, 1.02, z)), V((4, 1.02, z))], .034, "6b4f7c"), sheet(s, "Board", "54407a", [(-4, .92, z + .03), (4, .92, z + .03), (4, 1.28, z + .035), (-4, 1.28, z + .035)])]
        for i in range(7):
            x = -1.80 + .60 * i
            if (i, j) == (gap, 2):
                empty = V((x, 1.02, z + .04))
                continue
            lamps.append(small_lamp(s, (x, 1.02, z + .19), size))
            spots.append((V((x, .92, z + .19)), .055, .50))
    ring = [sheet(s, "Ring", "cbb4ff", [empty + V((np.cos(a) * .15, np.sin(a) * .08 - .03, .012)) for a in np.linspace(0, 6.283, 19)[:-1]], .9)]
    return wall, lamps, spots, empty, ring


# ---- 7, the heron's: one place is empty ----------------------------------------------------------------------------------
@scene("LostValley", "memory")
def the_empty_lamp(p, s):
    p.eye(s, (.0, -2.55, 1.42), (.0, 0, 1.40), 46)
    s.air("7a68c8", .5)
    s.sun(.9, "a9a0ff", -40, 40)
    wall, lamps, spots, empty, ring = lamps_wall(s)
    s.look = look(edge=.9, rim="ffd890")
    h = hood(s).at(.60, .02, 0, yaw=196)                    # his face stays above the picture's edge, in the dark
    s.lamp(h.spot("heart") + V((0, -.22, .06)), "ffc060", 7, .05)
    p.painting(np.ones((p.h, p.w, 3), F) * ink.rgb("241748"), come=(0, 0, 1.))
    p.people([*wall, *ring], lambda q: ink.grade(q, expose=.9, sat=.8, tint="c8b0ff"), land=False, come=(0, 0, 1.04), outer=1.)
    p.people(lamps, lambda q: ink.grade(q, expose=1.05, sat=.9), land=False, come=(0, 0, 1.04), outer=1.2)
    p.glow("ffb850", *spots, alpha=(.6, 1))
    p.people([h], lambda q: ink.grade(q, expose=.95, sat=.7, tint="cdb4ff"), land=False, come=(.03, 0, 1.06), outer=2.)
    his = h.root.matrix_world @ V((0, .22, 1.367))
    p.glow("ffc860", (his, .05, .9), (his, .20, .40), alpha=(.2, 1))
    p.glow("e4d4ff", (empty + V((0, 0, .16)), .10, .55), alpha=(0, 1))
    token(p, s, 7, (.09, .82)), veil(p, 7)


# ---- 8, the hounds': come back -------------------------------------------------------------------------------------------
@scene("OldCapital", "memory", "Valley")
def the_call(p, s):
    x, y, z = -8.2, -31.2, s.ground(-8.2, -31.2)
    p.eye(s, (x - .5, y + 3.6, z + 1.35), (x + .05, y - .8, z + 1.62), 48)
    lit(s, "Valley", 150, 30, .55, .8)
    s.without("LV_Glow", "LV_Kite")
    s.look = look(edge=1.1, rim="ffd890")
    h = hood(s).at(x + .50, y + .70, z).look((x - .5, y - 3, 0)).nod(-8)
    head = h.spot("Head")
    h.reach("_r", head + V((-.72, -.35, .34)), (.7, -.2, -1)).reach("_l", head + V((.62, -.30, .44)), (-.7, -.2, -1)).fingers("_r", .06).fingers("_l", .06)
    c = put_crown(s, h)
    a = lost(s, "KiteMaker_LookPast").at(x - .62, y - 1.9, z + .42).look((x + .4, y + 1.0, 0))
    faced(s, a, "calm")
    at = a.spot("chest")
    p.back([h, c, a], lambda q: ink.grade(remembered_as(q), expose=.74), come=(0, 0, 1.05))
    p.painting(ink.rays(p.w, p.h, "ffd890", p.on(at), range(0, 360, 20), .040, .60, .42, 2), add=True, alpha=(.1, 1), come=(0, 0, 1.))
    p.glow("e8c4ff", (at, .24, .75), alpha=(.2, 1))
    p.people([a], lambda q: ink.grade(q, expose=1.35, sat=.95, tint="f0dcff"), come=(0, .02, 1.03), alpha=(.05, .80), outer=1.)
    p.drift("splinter", 70, "f0dcff", .012, 5, come=(0, .10, .85))
    p.people([h], lambda q: ink.grade(q, expose=.95, sat=.6, tint="b8a0ff"), come=(0, -.01, 1.05), outer=2.)
    p.people([c], golden, come=(0, -.01, 1.05))
    p.glow(GOLD, (c.root.matrix_world.translation, .09, .5), alpha=(.3, 1))
    token(p, s, 8, (.09, .82)), veil(p, 8)


def put_crown(s, h):
    c = crown(s)
    put_on(h, c)
    return c
