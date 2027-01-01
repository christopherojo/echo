"""
The crown in nine pieces and the king's map, for the story pages.  blender -b --factory-startup -P things.py -- Crown Clasps Map Stops

Crown_1 to Crown_9 are the pieces in the order in which they are won (Crown_9 stays in the Lantern Keeper's hand); each has its own spire
like those on the game's own crown page. Clasp_10 to Clasp_12 are what the three guards between the kingdoms keep: a drum, a cable hook, an
oar with a ferry lantern, each over the break between the same two pieces as in the game. The map lies flat, 1.7 x 1.2 m, north away from the reader. PLACES says where everything is on it.
Stops: the small places on the way between two lands, drawn the same way, each to stand on the map only once the way has come to it.
"""
import random
import sys
from math import atan2, cos, degrees, pi, radians, sin
from pathlib import Path

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT.parents[1] / "LanternKeeper"))
from keeperkit import *

WHO = sys.argv[sys.argv.index("--") + 1:]
GOLD_, GOLD_HI, GOLD_LO = lin("d9a445"), lin("ffdf92"), lin("8f6426")
RADIUS = .128
ORDER = (5, 4, 6, 3, 7, 2, 8, 1, 9)                         # place on the crown, 1 to 9 from its left end round the front, of the 1st, 2nd ... piece


def keep(name, objects):
    o = joined(objects, name)
    return o


def save_(name):
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / f"{name}.blend"), compress=True)
    print("THING", name, {o.name: len(o.data.polygons) for o in bpy.data.objects if o.type == "MESH"})


def glowing(name, colour, strength=1.):
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*[c * strength for c in lin(colour)], 1)
    tk._m["glow"] = m
    return dict(mat="glow", tone=(1, 1), jitter=0, edge=0, bevel=0)


# ---- the crown ----------------------------------------------------------------------------------------------------------
def crown():
    start("CN", "a86bff", 5)
    gem = glowing("CN_gemlight", "9a5cff", 1.)
    ring = lambda a, r=0., h=0.: V((sin(a) * (RADIUS + r), cos(a) * (RADIUS + r), h))
    for piece, place in enumerate(ORDER):
        made, a0 = [], 2 * pi * (place - 5) / 9
        half = pi / 9 - .012
        rnd = random.Random(piece)
        kw = dict(weight=None, into=made, bevel=0, smooth=False)
        tint = worn(GOLD_, 30, .16)
        loops = []
        for k, t in enumerate(steps(-1, 1, 8)):             # the hoop, with a rim above and below; its broken ends are a little slanted
            a = a0 + half * t
            skew = lambda h: (.05 * sin(h * 140 + piece * 2.1)) if abs(t) == 1 else 0
            loops.append([ring(a + skew(h), r, h) for h, r in ((-.020, -.006), (-.020, .009), (-.013, .009), (-.010, .003), (.013, .003), (.016, .009), (.023, .009), (.023, -.006))])
        rings(loops, tint, tone=(.62, 1.18), jitter=.03, **kw)
        out, side_ = ring(a0, 1) - ring(a0), V((cos(a0), -sin(a0), 0))
        out.normalize()
        front = .5 + .5 * cos(a0)                           # taller in front
        tall = .105 + .062 * front ** 1.5
        # The spire: broad foot, waist, shoulders, a long point.
        outline = ((0, .034), (.20, .030), (.34, .033), (.52, .024), (.74, .0095), (1., .0012))
        base = ring(a0, .001, .018)
        lean = lambda h: out * (.018 * h ** 1.6)
        loops = []
        for h, w in outline:
            c = base + Z * tall * h + lean(h)
            loops.append([c + side_ * w, c + out * (.010 * (1 - h * .8)), c - side_ * w, c - out * (.007 * (1 - h * .8))])
        rings(loops, tint, tone=(.60, 1.22), jitter=.04, **kw)
        strip([(base + Z * tall * h + lean(h) + out * (.0106 * (1 - h * .8)), out) for h in (.50, .66, .84, .95)], [.0040, .0035, .0026, .001], None, GOLD_HI, None, into=made)
        for q in (1, -1):                                   # two small leaves beside it
            b = ring(a0 + q * half * .72, .002, .018)
            s = side_ * q
            hull([b + s * .010, b - s * .012, b + out * .007, b - out * .005, b + Z * tall * .20 + s * .009, b + Z * tall * .20 - s * .008 + out * .004, b + Z * tall * .44 + s * .006 + out * .005], tint, tone=(.62, 1.2), **kw)
            ball(b + Z * (tall * .44 + .004) + s * .006 + out * .005, .0055, GOLD_HI, None, 7, into=made)
        c = base + Z * tall * .30 + lean(.3) + out * .008    # its stone, in a gold bed
        for k, (r, o, colour) in enumerate(((.0205, .000, GOLD_HI), (.0150, .0045, None))):
            pts = [c + out * o + side_ * r * .78 * x + Z * r * z for x, z in ((1, 0), (0, 1.15), (-1, 0), (0, -1.15))]
            hull(pts + [c + out * (o + (.004 if k == 0 else .009)) + side_ * r * .4 * x + Z * r * .5 * z for x, z in ((1, 0), (0, 1), (-1, 0), (0, -1))], colour or GLOW, None, into=made, **(gem if k else dict(bevel=0, tone=(.7, 1.2), smooth=False)))
        for q in (1, -1):                                   # studs on the hoop
            stud(ring(a0 + q * half * .55, .004, .002), out, .0052, GOLD_HI, None, into=made, tone=(.7, 1.2))
        keep(f"Crown_{piece + 1}", made)
    save_("Crown")


# ---- its clasps ---------------------------------------------------------------------------------------------------------
HELD = {10: (4, 2), 11: (1, 3), 12: (5, 7)}                 # which two pieces, by the order in which they are won


def clasps():
    """Seen from far off, small and mostly from the inside of the crown: plain, large shapes that go over the hoop to both sides."""
    start("CL", "ffcf70", 6)
    lamp = glowing("CL_lamplight", "ffd878", 1.)
    kw = dict(weight=None, bevel=0, smooth=False)
    RED, SKIN, WOOD, ROPE, ROPE_LO, BLUE, HOOK = lin("d02f3c"), lin("fff0d8"), lin("7a4630"), lin("e9e4f4"), lin("a79fc0"), lin("4f86d8"), lin("fff2c4")
    for clasp, (one, two) in HELD.items():
        a = 2 * pi * ((ORDER[one - 1] + ORDER[two - 1]) / 2 - 5) / 9
        out, along = V((sin(a), cos(a), 0)), V((cos(a), -sin(a), 0))
        mid = V((sin(a) * RADIUS, cos(a) * RADIUS, 0))
        at = lambda x, h, o=0.: mid + along * x + Z * h + out * o
        made = []
        kw["into"] = made
        if clasp == 10:                                     # her drum: the hoop goes through it; two mallets stand crossed behind it
            tube([at(0, .030, -.030), at(0, .030, .032)], (.035, .035), RED, n=14, tone=(.8, 1.15), **kw)
            for o in (-.032, .030):
                tube([at(0, .030, o - .004), at(0, .030, o + .005)], (.040, .040), GOLD_HI, n=14, tone=(.75, 1.2), **kw)
            for o in (-.0375, .0365):
                tube([at(0, .030, o - .001), at(0, .030, o + .001)], (.0325, .0325), SKIN, n=14, tone=(.95, 1.1), **kw)
            for q in (1, -1):
                foot, head = at(-q * .034, -.030, -.001 + q * .006), at(q * .048, .118, -.001 + q * .006)
                tube([foot, head], (.0042, .0050), WOOD, n=6, **kw)
                ball(head, .0125, SKIN, n=8, **kw)
        elif clasp == 11:                                   # its hook, and the cable it hangs in round both pieces
            for q in (-1, 1):
                for k in range(3):
                    x = q * (.018 + .0125 * k)
                    line = [at(x + .003 * cos(t), .0015 + .0290 * sin(t), .0015 + .0165 * cos(t)) for t in (2 * pi * i / 12 for i in range(13))]
                    tube(line, [.0062] * 13, ROPE if k != 1 else ROPE_LO, n=6, **kw)
            tube([at(-.045, .004, -.018), at(.045, .004, -.018)], (.0075, .0075), ROPE, n=6, **kw)
            stem = [(-.010, -.030), (-.010, .036), (-.008, .066), (.004, .092), (.026, .102), (.048, .092), (.057, .070), (.050, .050), (.060, .038)]
            tube([at(-x, h, -.026) for x, h in stem], [.0100, .0100, .0102, .0105, .0104, .0096, .0080, .0052, .0015], HOOK, n=8, tone=(.72, 1.15), **kw)
            tube([at(.010, -.038, -.026), at(.010, -.016, -.026)], (.0145, .0145), HOOK, n=8, tone=(.7, 1.1), **kw)
        else:                                               # her oar over both pieces, and the lantern of the ferry
            face = (out * -.55 - Y * .85).normalized()      # its blade a little towards whoever looks from the south
            foot, top = at(.030, -.052, -.020), at(-.018, .150, -.030)
            way = (top - foot).normalized()
            side = way.cross(face).normalized()
            tube([foot, foot + way * .125], (.0052, .0050), WOOD, n=6, **kw)
            ball(foot, .0085, GOLD_HI, n=8, **kw)
            outline = ((.100, .006), (.118, .0165), (.150, .0205), (.182, .0200), (.206, .0130))
            rings([[foot + way * d + side * w, foot + way * d + face * .0045, foot + way * d - side * w, foot + way * d - face * .0045] for d, w in outline], BLUE, tone=(.8, 1.2), **kw)
            rings([[foot + way * d + side * w * 1.06 + face * .001, foot + way * d + face * .0058, foot + way * d - side * w * 1.06 + face * .001, foot + way * d - face * .0058] for d, w in ((.168, .0204), (.180, .0201))], SKIN, tone=(.9, 1.1), **kw)
            c = at(.006, .004, -.030)
            ball(c, .0225, GLOW, n=10, into=made, weight=None, **lamp)
            for h in (.021, -.021):
                tube([c + Z * (h - .0045), c + Z * (h + .0045)], (.0135, .0135), GOLD_HI, n=10, tone=(.7, 1.2), **kw)
            for q in range(4):
                b = pi / 4 + q * pi / 2
                tube([c + Z * h + V((sin(b), cos(b), 0)) * r for h, r in ((-.022, .010), (-.012, .0215), (0, .0248), (.012, .0215), (.022, .010))], [.0022] * 5, GOLD_LO, n=5, **kw)
            for q in (-1, 1):
                line = [at(q * .030 + .003 * cos(t), .0015 + .0275 * sin(t), .0015 + .0155 * cos(t)) for t in (2 * pi * i / 12 for i in range(13))]
                tube(line, [.0055] * 13, ROPE, n=6, **kw)
        keep(f"Clasp_{clasp}", made)
    save_("Clasps")


# ---- the map ------------------------------------------------------------------------------------------------------------
PLACES = {"Valley": (.02, -.40), "Coast": (-.50, -.27), "Pans": (-.66, -.03), "Wood": (-.44, .25), "March": (-.08, .40), "Pass": (.14, .41), "Forge": (.47, .24),
          "Fen": (.56, -.13), "Capital": (.02, .02)}
LAND_EDGE = ((-.62, -.40), (-.56, -.20), (-.68, .02), (-.66, .22), (-.50, .42), (-.24, .50), (.04, .53), (.30, .50), (.55, .43), (.68, .22), (.66, .02), (.72, -.16), (.60, -.34), (.34, -.44), (.12, -.52), (-.16, -.50), (-.40, -.42))


# How the paper lies, and what the little pictures on it are built of.
WASH = dict(bevel=0, tone=(.80, 1.12), jitter=.03)


def high(x, y):
    return .004 * sin(x * 9 + 1) * cos(y * 7) + .16 * max(0, abs(x) - .76) ** 1.3 * (1 if x > 0 else .8)


def box_(into, x, y, w, d, h, tint, z=0.):
    hull([V((x + sx * w / 2, y + sy * d / 2, high(x, y) + z + q * h)) for sx in (-1, 1) for sy in (-1, 1) for q in (0, 1)], lin(tint), None, into=into, **WASH)


def cone(into, x, y, r, h, tint, z=0., n=8, top=0.):
    lathe(V((x, y, high(x, y) + z)), Z, ((0, r), (h, max(top, .0008))), lin(tint), None, n, into=into, smooth=False, **{k: v for k, v in WASH.items() if k != "bevel"})


def tower(into, x, y, r, h, tint, roof, n=8):
    cone(into, x, y, r, h, tint, 0, n, r * .88)
    cone(into, x, y, r * 1.35, h * .42, roof, h, n)


def the_map():
    start("MP", "a86bff", 9)
    PAPER, PAPER_LO, INKY = lin("e2c997"), lin("b98f5b"), lin("4a3226")
    made = []
    # The sheet: worn edges, stains.
    rows = []
    for j, v in enumerate(steps(-1, 1, 26)):
        row = []
        for i, u in enumerate(steps(-1, 1, 38)):
            rag = lambda t, k: (.012 * noise.noise(V((t * 9, k, 0))) + .010 * noise.noise(V((t * 31, k, 3))))
            x = u * (.87 + (rag(v, 1 if u > 0 else 2) if abs(u) == 1 else 0))
            y = v * (.60 + (rag(u, 5 if v > 0 else 6) if abs(v) == 1 else 0))
            row.append((V((x, y, high(x, y))), Z))
        rows.append(row)
    def paper(p):
        edge = max(abs(p.x) / .87, abs(p.y) / .60)
        c = PAPER.lerp(PAPER_LO, clamp((edge - .80) / .22) * .75 + .22 * clamp(noise.noise(V((p.x * 4, p.y * 4, 1))) + .1))
        return c * (1 + .06 * noise.noise(V((p.x * 30, p.y * 30, 0))))
    sheet(rows, paper, None, .004, False, into=made, tone=(.97, 1.02), jitter=.004)
    lay = lambda x, y, o=.0015: V((x, y, high(x, y) + o))
    line = lambda pts, w, tint, into, o=.0022: strip([(lay(x, y, o), Z) for x, y in pts], w, None, tint, None, into=into)
    # The sea in a wash, the land over it, the coast in ink.
    coast = [(p.x, p.y) for p in spline([(x, y, 0) for x, y in LAND_EDGE + LAND_EDGE[:1]], 7)][:-1]
    rough = [(x * (1 + .018 * noise.noise(V((x * 14, y * 14, 2)))), y * (1 + .03 * noise.noise(V((x * 14, y * 14, 7))))) for x, y in coast]
    outer = [(x * 1.115, y * 1.09) for x, y in rough]
    bm = bmesh.new()
    a, b = [bm.verts.new(lay(x, y, .0010)) for x, y in rough], [bm.verts.new(lay(x, y, .0008)) for x, y in outer]
    for i in range(len(a)):
        bm.faces.new((a[i], a[(i + 1) % len(a)], b[(i + 1) % len(a)], b[i]))
    commit(bm, lambda p: lin("8fb6b8").lerp(PAPER, .25 + .3 * noise.noise(p * 9)), None, into=made, bevel=0, tone=(.95, 1.05), jitter=0, edge=0)
    line(rough + rough[:1], .0062, INKY, made)
    line([(x * 1.05, y * 1.042) for x, y in rough + rough[:1]], .0022, lin("6f8f96"), made)
    line([(x * 1.095, y * 1.075) for x, y in rough + rough[:1]], .0016, lin("7f9fa4"), made)
    # Borders between the kingdoms, dotted, from the capital outward; the river.
    for deg_ in (238, 185, 128, 62, 12, 302):
        r_ = radians(deg_)
        for t in steps(.22, .60, 13):
            x, y = cos(r_) * t * 1.05, sin(r_) * t * .80
            q = (cos(r_ + .1) * .010, sin(r_ + .1) * .010)
            line([(x - q[0], y - q[1]), (x + q[0], y + q[1])], .0034, lin("8a6242"), made)
    for path in (((-.02, .30), (-.09, .20), (-.05, .12), (-.12, .02), (-.10, -.10), (-.05, -.20), (-.10, -.30), (-.06, -.40), (-.10, -.52)), ((.30, .32), (.27, .20), (.33, .08), (.44, -.02), (.52, -.10), (.70, -.12))):
        line([(p.x, p.y) for p in spline([(x, y, 0) for x, y in path], 5)], .011, lin("7faab0"), made, .0018)
    keep("Map_Sheet", made)

    # Every place as a little stand-up picture, the way old maps show towns: seen from the south.
    def coast_(into, x, y):
        for dx, dy, w, h in ((-.05, .035, .034, .040), (-.012, .045, .040, .052), (.034, .036, .034, .038), (-.034, .006, .030, .030), (.012, .010, .034, .034), (.052, .004, .028, .028)):
            box_(into, x + dx, y + dy, w, .024, h, "f6efe2")
            box_(into, x + dx, y + dy, w * 1.06, .026, .006, "3f7fc0", h)
        cone(into, x - .100, y - .010, .017, .100, "fbf6ec", 0, 9, .012)
        cone(into, x - .100, y - .010, .017, .012, "d8453a", .100, 9, .015)
        cone(into, x - .100, y - .010, .014, .020, "d8453a", .118, 9)
    def pans_(into, x, y):
        for k, (dx, dy, r) in enumerate(((-.05, .02, .034), (.02, .04, .030), (.0, -.02, .036), (.065, -.004, .028))):
            cone(into, x + dx, y + dy, r, .006, "e7c3d6" if k % 2 else "d6d3ee", 0, 9, r * .92)
        box_(into, x + .05, y + .055, .020, .020, .050, "e8dcc8")
        cone(into, x + .05, y + .055, .017, .020, "3f6fc0", .050)
        for q in range(4):
            a_ = q * pi / 2 + .5
            tube([V((x + .05, y + .040, high(x, y) + .052)), V((x + .05 + cos(a_) * .034, y + .038, high(x, y) + .052 + sin(a_) * .034))], (.003, .0055), lin("f4ecdd"), None, n=4, into=into, bevel=0)
    def wood_(into, x, y):
        rnd = random.Random(3)
        for k in range(17):
            a_, r = rnd.uniform(0, 2 * pi), rnd.uniform(.0, 1) ** .6
            px, py, s = x + cos(a_) * r * .100, y + sin(a_) * r * .056, rnd.uniform(.8, 1.25)
            cone(into, px, py, .004 * s, .024 * s, "6b4030")
            for j in range(3):
                cone(into, px, py, (.021 - .005 * j) * s, .026 * s, ("41643a", "557d3d", "6d9a45")[j], (.016 + .015 * j) * s, 7)
    def march_(into, x, y):
        for dx, dy, r, h in ((-.075, .035, .050, .085), (-.012, .050, .062, .120), (.055, .038, .048, .080), (-.045, .0, .036, .055), (.028, .008, .040, .060)):
            cone(into, x + dx, y + dy, r, h, "8d90a8", 0, 6)
            cone(into, x + dx, y + dy, r * .46, h * .455, "ffffff", h * .555, 6)
        for dx, h in ((-.018, .044), (.0, .062), (.018, .046)):
            tower(into, x + dx - .01, y - .030, .009, h, "6f748f", "7d2f3a", 6)
    def pass_(into, x, y):
        cone(into, x, y, .050, .090, "7f82a0", 0, 6)
        cone(into, x, y, .023, .042, "ffffff", .050, 6)
        cone(into, x + .055, y - .012, .036, .060, "8d90a8", 0, 6)
        cone(into, x + .055, y - .012, .016, .028, "ffffff", .034, 6)
    def forge_(into, x, y):
        cone(into, x + .02, y + .045, .080, .085, "a65a40", 0, 7, .040)
        cone(into, x + .02, y + .045, .036, .006, "ff9a3c", .084, 7, .034)
        for dx, dy, h in ((-.060, .0, .034), (-.026, -.018, .040), (.012, -.026, .034), (.050, -.012, .040), (.080, .004, .030)):
            box_(into, x + dx, y + dy, .028, .022, h, "c9785a")
            cone(into, x + dx, y + dy, .021, .014, "8f3a30", h, 4)
        for dx in (-.042, .034):
            cone(into, x + dx, y + .008, .010, .076, "7a4036", 0, 7, .007)
        for dx, dz in ((-.042, .080), (.034, .080), (.02, .094)):
            tube([V((x + dx + .018 * sin(t * 5) + .02 * t, y + .010, high(x, y) + dz + .075 * t)) for t in steps(0, 1, 6)], (.006, .010, .012, .014, .013, .010, .003), lin("6a5560"), None, n=6, into=into, bevel=0)
    def fen_(into, x, y):
        cone(into, x, y, .105, .003, "6d8fb8", 0, 16, .100)
        for dx, dy, s in ((-.052, .020, 1.), (.0, .036, 1.25), (.056, .016, .95), (-.020, -.022, .9)):
            for q in (-1, 1):
                box_(into, x + dx + q * .012 * s, y + dy, .004, .004, .018, "5a3a34")
            box_(into, x + dx, y + dy, .036 * s, .024, .022 * s, "7c4a44", .018)
            cone(into, x + dx, y + dy, .033 * s, .020 * s, "3f3a78", .018 + .022 * s, 4)
    def valley_(into, x, y):
        for dx, dy, s in ((-.070, .012, 1.), (.078, .030, .9), (.050, -.022, .75)):
            cone(into, x + dx, y + dy, .006 * s, .034 * s, "6b4238")
            for ox, oz, r in ((-.014, .044, .018), (.013, .048, .020), (0, .062, .019)):
                ball(V((x + dx + ox * s, y + dy, high(x, y) + oz * s)), r * s, lin("f29ab8"), None, 7, into=into)
        for dx, h in ((-.024, .036), (.016, .030)):
            box_(into, x + dx, y + .020, .032, .024, h, "eadcc4")
            cone(into, x + dx, y + .020, .025, .018, "a5563f", h, 4)
        band(V((x + .046, y + .020, high(x, y) + .024)), Y, .015, .022, .004, lin("7a5038"), None, 12, into=into, bevel=0)
    def capital_(into, x, y):
        cone(into, x, y, .088, .016, "d8cdb8", 0, 12, .080)
        for dx, dy, r, h in ((-.055, .0, .011, .058), (.055, .0, .011, .058), (-.032, .028, .013, .078), (.032, .028, .013, .078), (0, .034, .017, .112), (-.026, -.022, .010, .046), (.026, -.022, .010, .046)):
            tower(into, x + dx, y + dy, r, .016 + h, "f7f0e2", "d9a445")
        box_(into, x, y - .034, .040, .014, .034, "efe6d4", .012)
        box_(into, x, y - .042, .014, .004, .022, "4a3226", .012)
    for name, draw in dict(Coast=coast_, Pans=pans_, Wood=wood_, March=march_, Pass=pass_, Forge=forge_, Fen=fen_, Valley=valley_, Capital=capital_).items():
        into = []
        draw(into, *PLACES[name])
        keep(f"Map_{name}", into)

    # What eats the valley: roots that go out from one spot, four times as far each time you look.
    violet = lin("5b2f9e")
    vx, vy = PLACES["Valley"]
    glow = glowing("MP_tanglelight", "a259ff", 1.1)
    for stage, reach in enumerate((.10, .19, .30, .42)):
        into, rnd = [], random.Random(40 + stage)
        n = 7 + stage * 5
        for k in range(n):
            a_ = 2 * pi * (k + rnd.uniform(-.3, .3)) / n
            long_ = reach * rnd.uniform(.62, 1.05)
            start__ = 0 if stage == 0 else long_ * .35
            pts, r_ = [], a_
            px, py = vx + cos(a_) * start__, vy + sin(a_) * start__ * .8
            for j in range(9):
                pts.append((px, py))
                r_ += rnd.uniform(-.42, .42)
                px, py = px + cos(r_) * (long_ - start__) / 8, py + sin(r_) * (long_ - start__) / 8 * .85
            if py < -.57 or abs(px) > .82:
                continue
            up = [.006 + .030 * abs(sin(j * 1.25 + k)) * (1 - j / 8) for j in range(9)]
            wide_ = [(.0082 + .0025 * stage) * (1 - j / 8.4) + .0012 for j in range(9)]
            path = spline([V((x, y, high(x, y) + h)) for (x, y), h in zip(pts, up)], 3)
            radii = [lerp(wide_[int(i / 3)], wide_[min(8, int(i / 3) + 1)], (i % 3) / 3) for i in range(len(path))]
            tube(path, radii, lambda p: violet * (1 + .5 * noise.noise(p * 40)), None, n=6, into=into, bevel=0, tone=(.55, 1.25))
            tube([p + Z * (r * .72) for p, r in zip(path[:-3], radii)], [r * .42 for r in radii[:-3]], GLOW, None, n=4, into=into, **glow)
            for j in (2, 4, 6):                             # thorns
                p, q = path[j * 3], V((rnd.uniform(-1, 1), rnd.uniform(-1, 1), 1.2)).normalized()
                cone_at = [p + V((cos(b), sin(b), 0)) * .0045 for b in (0, 2.1, 4.2)]
                hull(cone_at + [p + q * rnd.uniform(.014, .028)], violet * .8, None, into=into, bevel=0, tone=(.6, 1.2))
        keep(f"Map_Tangle_{stage + 1}", into)
        stain, rows = [], []
        for k in range(72):
            a_ = 2 * pi * k / 72
            r_ = reach * (.72 + .30 * noise.noise(V((cos(a_) * 2.2, sin(a_) * 2.2, stage * 3.))) + (.16 if k % 2 else -.10) * (.4 + abs(noise.noise(V((k * 1.7, stage, 0))))))
            rows.append((vx + cos(a_) * r_, max(-.575, vy + sin(a_) * r_ * .82)))
        fan([lay(x, y, .0030 + .0003 * stage) for x, y in rows], lay(vx, vy, .0032 + .0003 * stage), Z, lin("7a5796"), None, into=stain)
        keep(f"Map_Stain_{stage + 1}", stain)

    # The king's cross, two strokes of a broad brush.
    for name, (p, q) in dict(X1=((-.155, .150), (.150, -.135)), X2=((.150, .145), (-.150, -.140))).items():
        into, rnd = [], random.Random(8 if name == "X1" else 9)
        rows = []
        n = 26
        for i in range(n + 1):
            t = i / n
            c = (vx + lerp(p[0], q[0], t) + .008 * sin(t * 5), vy + (lerp(p[1], q[1], t) + .010 * sin(t * 3)) * .85)
            w = .020 * (.75 + .5 * sin(pi * min(1, t * 1.25)) - .35 * max(0, t - .75) * 4 * .8) * (1 + rnd.uniform(-.10, .10))
            d = V((q[0] - p[0], q[1] - p[1], 0)).normalized()
            s = V((-d.y, d.x, 0))
            rows.append([(V((c[0], c[1], .072)) + s * w * k, Z) for k in (-1, -.35, .35, 1)])
        sheet(rows, lin("a01622"), None, .002, False, into=into, tone=(.9, 1.05), jitter=.03)
        keep(f"Map_{name}", into)
    save_("Map")


# ---- the small places on the way -----------------------------------------------------------------------------------------
STOPS = {"Muster": (.040, .325), "Mile": (.303, .332), "Span": (.545, .055), "Ferry": (.360, -.245)}


def stops():
    start("ST", "a86bff", 9)

    def muster(into, x, y):                                 # a round place in the snow, lances round it, and nobody in the middle
        cone(into, x, y, .062, .010, "8d90a8", 0, 14, .058)
        cone(into, x, y, .056, .003, "ffffff", .010, 14, .054)
        for k in range(9):
            a_ = radians(-14 + 208 * k / 8)
            px, py = x + cos(a_) * .050, y + sin(a_) * .046
            cone(into, px, py, .0024, .050, "6b4030", .010, 5, .0014)
            box_(into, px + .009, py, .016, .0025, .011, "c0303c", .046)

    def span(into, x, y):                                   # two gate towers over a gorge, and what hangs between them
        cone(into, x, y - .004, .040, .0025, "4a3226", 0, 12, .036)
        for q in (-1, 1):
            hull([V((x + q * (.030 + a_ * .050), y + b_ * (.034 - .008 * a_), high(x, y) + c_ * .016)) for a_ in (0, 1) for b_ in (-1, 1) for c_ in (0, 1)], lin("b9835a"), None, into=into, **WASH)
            for w in (-1, 1):
                box_(into, x + q * .038, y + w * .014, .012, .008, .066, "8f6248", .014)
            box_(into, x + q * .038, y, .013, .036, .008, "a8775a", .062)
            cone(into, x + q * .038, y, .0085, .012, "5f8f7c", .070, 8, .004)
        box_(into, x, y, .070, .018, .005, "7a4a32", .015)
        for w in (-1, 1):
            line_ = [(-.100, .012), (-.072, .044), (-.038, .078), (-.018, .046), (0, .036), (.018, .046), (.038, .078), (.072, .044), (.100, .012)]
            tube([V((x + a_, y + w * .013, high(x, y) + b_)) for a_, b_ in line_], [.0022] * 9, lin("4c4458"), None, n=5, into=into, bevel=0)

    def ferry(into, x, y):                                  # a broad flat ferry on the marsh, its lamp at the mast
        cone(into, x, y, .078, .003, "6d8fb8", 0, 16, .074)
        c_ = [(-.040, .012), (-.026, .026), (.026, .026), (.040, .012), (.040, -.012), (.026, -.026), (-.026, -.026), (-.040, -.012)]
        hull([V((x + a_ * k, y + b_ * k, high(x, y) + h)) for a_, b_ in c_ for k, h in ((.94, .003), (1., .016))], lin("8a4450"), None, into=into, **WASH)
        for a_, b_ in c_:
            box_(into, x + a_ * .95, y + b_ * .95, .0036, .0036, .012, "5a2f3c", .016)
        cone(into, x, y, .0042, .060, "5a2f3c", .016, 6, .003)
        ball(V((x + .012, y - .004, high(x, y) + .060)), .0105, lin("ffd878"), None, 8, into=into)
        tube([V((x, y, high(x, y) + .073)), V((x + .013, y - .004, high(x, y) + .072))], (.002, .002), lin("5a2f3c"), None, n=4, into=into, bevel=0)
        for q in range(7):                                  # reeds
            a_ = .5 + q * .42
            cone(into, x + cos(a_) * .066, y + sin(a_) * .056, .0030, .030 + .006 * (q % 3), "d9b45c", 0, 5)

    def mile(into, x, y):                                   # a thicket of roots, and the couriers' path that goes through it all the same
        violet, rnd = lin("a67cff"), random.Random(5)
        cone(into, x, y, .084, .004, "c3a9e4", 0, 15, .080)
        way = [(p.x, p.y) for p in spline([(x + a_, y + b_, 0) for a_, b_ in ((-.020, -.082), (-.034, -.052), (-.010, -.026), (.016, -.004), (.008, .026), (.0, .070))], 5)]
        for q, (a_, b_) in enumerate(zip(way, way[1:])):
            n_ = V((b_[1] - a_[1], a_[0] - b_[0], 0)).normalized() * (.0165 - .0060 * q / len(way))
            hull([V((c_[0], c_[1], high(x, y) + h)) + n_ * k for c_ in (a_, b_) for k in (-1, 1) for h in (.003, .0085)], lin("ffe9b8"), None, into=into, **WASH)
        # (from, to, as seen from the middle; how high, how thick): two bushes of them beside the path, and two right over it
        for a_, b_, up, thick in (((-.076, -.014), (-.036, .012), .050, .0092), ((-.066, .026), (-.022, .044), .060, .0088), ((.040, -.040), (.078, -.012), .046, .0092), ((.036, .008), (.074, .034), .058, .0088),
                                  ((-.044, .020), (.048, .030), .076, .0094), ((-.030, .052), (.034, .056), .088, .0084)):
            a_, b_ = V((x + a_[0], y + a_[1], high(x, y))), V((x + b_[0], y + b_[1], high(x, y)))
            path = spline([a_.lerp(b_, t) + V((rnd.uniform(-.004, .004), rnd.uniform(-.004, .004), up * (4 * t * (1 - t)) ** .6)) for t in steps(0, 1, 7)], 2)
            tube(path, [thick * (1.1 - .35 * i / len(path)) for i in range(len(path))], lambda p: violet * (1 + .3 * noise.noise(p * 40)), None, n=7, into=into, bevel=0, tone=(.62, 1.25))

    for name, draw in dict(Muster=muster, Mile=mile, Span=span, Ferry=ferry).items():
        into = []
        draw(into, *STOPS[name])
        keep(f"Stop_{name}", into)
    save_("Stops")


if __name__ == "__main__":
    if "Crown" in WHO:
        crown()
    if "Clasps" in WHO:
        clasps()
    if "Map" in WHO:
        the_map()
    if "Stops" in WHO:
        stops()
