"""Four things in the way that give way to one combined move each, for the game's MoveDoor.

blender -b --factory-startup --python-exit-code 1 -P build.py

  Board     the war front: a siege board, held upright by one rope high over everybody's head (a leaping light cuts it)
  Wedge     the salt pans: a wedge in the crack of a wall of salt (a falling heavy drives it in)
  Withies   the Greenwood: living shoots knotted across the road, which bend away from a slow blade (a slash out of a roll)
  Log       the Highmarch: a ram stuck in a wall of snow (a long lunge drives it through)

Every door stands at the origin with the way through along +z. A piece that moves is a model of its own round its pivot; the pivots
go into FBX/doors.json
together with how it moves (places.py). Each door's Side pieces stay for good; its Rest is what lies there afterwards.
"""
import sys, json
from pathlib import Path
sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parent
sys.path[:0] = [str(ROOT), str(ROOT.parent)]
import bpy
from scenekit import *
from places import DOORS

bpy.ops.wm.read_factory_settings(use_empty=True)
PAINT = material("MD_painted", "c0a080")
GROUND = json.loads((ROOT / "ground.json").read_text())
modules, pivots = [], {}


class Piece(Module):
    """A module modelled in its door's axes and kept round its own pivot."""
    def __init__(self, name, pivot=(0, 0, 0)):
        super().__init__(f"MD_{name}", PAINT)
        self.pivot = V(pivot)
        modules.append(self)
        pivots[self.name] = [round(c, 3) for c in pivot]

    def add(self, points, faces, colors, uvs=None):
        super().add([V(p) - self.pivot for p in points], faces, colors, uvs)


def ground(door, u, v):
    """The height of the land under a place of a door."""
    rows = GROUND[door]
    a, b = max(-24, min(23.99, u * 2)), max(-6, min(11.99, v * 2))
    i, k = math.floor(a), math.floor(b)
    s, t = a - i, b - k
    at = lambda p, q: rows[f"{p},{q}"]
    return (at(i, k) * (1 - s) + at(i + 1, k) * s) * (1 - t) + (at(i, k + 1) * (1 - s) + at(i + 1, k + 1) * s) * t


def rope(module, points, r, tint=ROPE, n=6):
    for a, b in zip(points, points[1:]):
        tube(module, a, b, r, r, tint * random.uniform(.88, 1.06), n=n, bevel=0, ao=0, jitter=.05)


def sag(a, b, drop, n=8):
    a, b = V(a), V(b)
    return [a.lerp(b, i / n) - V((0, drop * 4 * (i / n) * (1 - i / n), 0)) for i in range(n + 1)]


def bend(points, n=10):
    """A smooth line through a few points."""
    p = [V(points[0])] + [V(q) for q in points] + [V(points[-1])]
    out = []
    for i in range(1, len(p) - 2):
        for k in range(n):
            t = k / n
            out.append(.5 * (2 * p[i] + (p[i + 1] - p[i - 1]) * t + (2 * p[i - 1] - 5 * p[i] + 4 * p[i + 1] - p[i + 2]) * t * t + (3 * p[i] - p[i - 1] - 3 * p[i + 1] + p[i + 2]) * t ** 3))
    return out + [p[-2]]


def cloth(module, rows, tint):
    loft(rows, tint, module)


# ---- the war front: the board on its rope ------------------------------------------------------------------------------------------
random.seed(11)
RAG, RAG_LIT = lin("c8323c"), lin("e4574f")
HALF, TALL, LEAN = 1.86, 2.35, radians(9)
side = Piece("BoardSide")
for e in (-1, 1):
    at = V((e * 2.12, ground("Board", e * 2.12, 0) - .3, 0))
    tube(side, at, V((e * 2.06, 3.62, 0)), .17, .14, TIMBER[0], n=8, bevel=.02, ao=.35)
    box(side, (e * 2.08, 3.0, 0), (.4, .1, .4), tint=IRON, bevel=.02)
    pole(side, (e * 2.75, ground("Board", e * 2.75, .9) - .2, .95), (e * 2.1, 2.2, .06), .085, TIMBER[1])
    lashing(side, (e * 2.09, 3.44, 0), (0, 1, 0), .2, turns=5)
tube(side, (-2.62, 3.46, -.16), (2.62, 3.5, -.16), .13, .13, TIMBER[2], n=8, bevel=.02, ao=.1)
# Stakes from the old wall to the bank, leaning to the enemy who came from the north; they are lower than the board.
for lo, hi in ((-5.9, -2.5), (2.5, 6.3)):
    u = lo
    while u < hi:
        y, tall = ground("Board", u, 0), random.uniform(1.65, 1.95)
        foot, tip = V((u, y - .25, .04)), V((u + random.uniform(-.06, .06), y + tall, random.uniform(.12, .26)))
        r, tint = random.uniform(.105, .135), random.choice(TIMBER)
        neck = foot.lerp(tip, .86)
        tube(side, foot, neck, r, r * .94, tint, n=7, bevel=.012, ao=.4)
        tube(side, neck, tip, r * .94, .018, tint.lerp(CREAM[0], .55), n=7, bevel=0, ao=0)
        u += r * 2 + random.uniform(.015, .05)
    for h in (.55, 1.25):
        a, b = V((lo + .1, ground("Board", lo, 0) + h, -.12)), V((hi - .1, ground("Board", hi, 0) + h, -.12))
        if hi > 0:  # the bank rises: the rail follows it in two lengths
            m = V((4.6, ground("Board", 4.6, 0) + h, -.12))
            pole(side, a, m, .055, TIMBER[3]); pole(side, m, b, .055, TIMBER[3])
        else:
            pole(side, a, b, .055, TIMBER[3])

def leaning(u, h, v=0.):
    return V((u, .06 + cos(LEAN) * h - sin(LEAN) * v, .1 + sin(LEAN) * h + cos(LEAN) * v))

board = Piece("Board", (0, .06, .1))
w = HALF * 2 / 9
for k in range(9):
    u, tall, tint = -HALF + w * (k + .5), TALL + random.uniform(-.09, .05), random.choice(WOOD)
    hull(board, [leaning(u + e * w * .485, h, v) for e in (-1, 1) for h in (0, tall) for v in (-.045, .045)], tint, bevel=.014, ao=.3, jitter=.05)
for h in (.42, 1.86):
    for v in (-.09, .09):
        hull(board, [leaning(e * (HALF - .04), h + s * .1, v + q * .045) for e in (-1, 1) for s in (-1, 1) for q in (-1, 1)], TIMBER[1], bevel=.015, ao=.1)
    for k in range(9):
        p, q = leaning(-HALF + w * (k + .5), h, -.13), leaning(-HALF + w * (k + .5), h, -.17)
        tube(board, p, q, .04, .028, IRON, n=6, bevel=0, ao=0)
# A bright band on the wood where the rope holds it, worn by many blows that only shook it.
EYE = leaning(0, 2.16, -.16)
tube(board, leaning(0, 2.16, -.02), EYE, .13, .13, IRON, n=10, bevel=.015, ao=0)
hull(board, [leaning(e * .3, 2.16 + s * .14, -.05 - q * .02) for e in (-1, 1) for s in (-1, 1) for q in (0, 1)], IRON * 1.25, bevel=.012, ao=0)

BEAM = V((0, 3.48, -.16))
KNOT = V((0, 2.72, -.42))
cord = Piece("BoardRope", BEAM)
for off in (-.05, .05):
    rope(cord, [BEAM + V((off, .02, -.16)), KNOT + V((off, 0, 0))], .07)
    rope(cord, [KNOT + V((off, 0, 0)), EYE + V((off, .02, -.02))], .07)
rope(cord, [BEAM + V((0, sin(a) * .17, cos(a) * .17)) + V((k * .02 - .06, 0, 0)) for k, a in enumerate(i * pi / 3 for i in range(8))], .045)
lump(cord, KNOT, .25, RAG, squash=1.05, n=12, bevel=.02, ao=.1)
lump(cord, KNOT + V((.02, .03, -.14)), .15, RAG_LIT, squash=1, n=10, bevel=.01, ao=0)
for e, long in ((-1, .95), (1, .72)):
    rows = []
    for i in range(6):
        t = i / 5
        c = KNOT + V((e * (.1 + .3 * t), -.08 - long * t, -.14 - .08 * sin(t * 4)))
        wide = .1 + .09 * t
        rows.append([c + V((-wide, .03 * e, 0)), c + V((0, 0, -.035)), c + V((wide, -.03 * e, 0))])
    cloth(cord, rows, RAG if e < 0 else RAG_LIT)

rest = Piece("BoardRest")
rope(rest, [BEAM + V((0, sin(a) * .17, cos(a) * .17)) + V((k * .02 - .06, 0, 0)) for k, a in enumerate(i * pi / 3 for i in range(8))], .045)
rope(rest, [BEAM + V((0, 0, -.16)), BEAM + V((.02, -.3, -.2)), BEAM + V((.07, -.46, -.17))], .05)
tuft(rest, BEAM + V((.07, -.5, -.17)), .1, 6, (ROPE, ROPE * 1.1), back=True)

# ---- the salt pans: the wedge in the wall of salt ----------------------------------------------------------------------------------
random.seed(23)
SALT, SALT_ROSE, SALT_SHADE = lin("fbeef2"), lin("efb4cb"), lin("a493d6")
TILE, SHIP = [lin(h) for h in ("3a5bb0", "456bc6")], [lin(h) for h in ("7b5a50", "6a4b45", "8b685a")]


def salt(module, at, size, lean=0., roll=0., tint=None, top=.55):
    """A block of grown salt: six-sided, broken off slantwise."""
    put = frame(at, random.uniform(0, 60), lean, roll)
    w, h, d = size
    points = []
    for k in range(6):
        a = k * pi / 3 + random.uniform(-.2, .2)
        points += [put((cos(a) * w * .5, 0, sin(a) * d * .5)), put((cos(a) * w * .5 * top, h * random.uniform(.8, 1.06), sin(a) * d * .5 * top))]
    hull(module, points, tint or random.choice((SALT, SALT.lerp(SALT_ROSE, .4), SALT_ROSE, SALT.lerp(SALT_SHADE, .5))), bevel=.03, ao=.3, jitter=.05)


def half(module, e):
    """One half of the wall, with the crack's face towards the middle."""
    for k in range(3):      # the thick body, in courses that show the crack running down from the wedge
        y, tall = k * .52, .56
        gap = .05 + .075 * k
        reach = 1.98 - .1 * k
        front, back = -.42 + .05 * k, .44 - .06 * k
        n = lambda a: a + random.uniform(-.05, .05)
        points = [V((e * n(q), h, n(v))) for q in (gap + .05, reach) for h in (y - (.2 if k == 0 else 0), y + tall) for v in (front, back)]
        points += [V((e * gap, y + tall * .5, n((front + back) / 2)))]
        hull(module, points, (SALT.lerp(SALT_SHADE, .5), SALT_ROSE, SALT.lerp(SALT_ROSE, .6))[k], bevel=.05, ao=.25, jitter=.05)
    for u, v, w, h, lean, roll in ((.52, .08, .42, 2.0, -4, -5), (.98, -.1, .5, 2.2, 2, -9), (1.42, .1, .5, 1.95, -3, -14), (1.72, -.12, .46, 1.7, 5, -20), (1.2, -.36, .3, 1.1, -16, -6), (.72, -.4, .24, .8, -18, 3), (1.62, -.4, .26, .9, -14, -12)):
        salt(module, (e * u, -.12, v), (w, h, w), lean, roll * e)
    # The crack's edges are deep and lilac, so that it is seen from the head of the stair.
    crack = [(.03, .0), (.12, .32), (.04, .62), (.16, .95), (.1, 1.3), (.24, 1.62)]
    for (a, y0), (b, y1) in zip(crack, crack[1:]):
        hull(module, [V((e * q, y, v)) for q, y in ((a, y0), (b, y1), (a + .1, y0), (b + .1, y1)) for v in (-.47 + y0 * .03, -.4)], SALT_SHADE * .3, bevel=0, ao=0, jitter=.03)
    for a, b in (((.12, .95), (.52, 1.12)), ((.52, 1.12), (.74, 1.02)), ((.06, .5), (.42, .4)), ((.42, .4), (.6, .22))):
        hull(module, [V((e * p[0], p[1] + s * .04, v)) for p in (a, b) for s in (-1, 1) for v in (-.49, -.4)], SALT_SHADE * .3, bevel=0, ao=0, jitter=.03)


left, right = Piece("WedgeLeft", (-1.9, 0, 0)), Piece("WedgeRight", (1.9, 0, 0))
half(left, -1)
half(right, 1)
wedge = Piece("Wedge")
HEAD, POINT = V((0, 2.02, -.36)), V((0, .6, -.16))
axis = (HEAD - POINT).normalized()
across = V((1, 0, 0)).cross(axis).normalized()
hull(wedge, [HEAD + V((e * .29, 0, 0)) + across * s * .3 for e in (-1, 1) for s in (-1, 1)] + [POINT + V((e * .03, 0, 0)) + across * s * .2 for e in (-1, 1) for s in (-1, 1)], SHIP[0], bevel=.025, ao=.3)
for d, wide, deep, tint in ((-.04, .37, .37, BRASS_LIT), (-.5, .25, .31, TILE[1])):     # its brass head, and a blue ring that shows how far it is in
    c = HEAD + axis * d
    hull(wedge, [c + V((e * wide, 0, 0)) + across * s * deep + axis * q * (.13 if d > -.1 else .06) for e in (-1, 1) for s in (-1, 1) for q in (-1, 1)], tint, bevel=.03, ao=0)
for k in range(5):   # dents: others have struck it from above
    a = k * 1.3
    lump(wedge, HEAD + axis * .08 + V((cos(a) * .2, 0, 0)) + across * sin(a) * .2, .06, BRASS * .6, squash=.5, bevel=0, ao=0)

sill = Piece("WedgeRest")
for e in (-1, 1):       # low heaps at the sides; the way between them is free
    for k in range(9):
        u, v = random.uniform(1.45, 2.1), random.uniform(-.75, 1.1)
        y = ground("Wedge", e * u, v)
        lump(sill, (e * u, y + .03, v), random.uniform(.14, .3), random.choice((SALT, SALT.lerp(SALT_ROSE, .5), SALT.lerp(SALT_SHADE, .4))), squash=.6, bevel=.02)
    salt(sill, (e * 1.95, ground("Wedge", e * 1.95, .3) - .1, .25), (.42, .75, .42), 0, -38 * e)
for k in range(14):
    u, v = random.uniform(-1.4, 1.4), random.uniform(-.8, 1.3)
    lump(sill, (u, ground("Wedge", u, v) + .005, v), random.uniform(.04, .09), SALT, squash=.35, bevel=0)
box(sill, (0, ground("Wedge", 0, -.1) + .015, -.1), (.72, .05, .72), tint=BRASS_LIT, bevel=.02, ao=0)    # the wedge's head, level with the floor

# Outside the rails: salt that ties the wall to the land, and stays.
salt_side = Piece("WedgeSide")
for e in (-1, 1):
    for u, v, w, h, roll in ((2.36, .05, .55, 1.75, -8), (2.7, -.15, .5, 1.25, -20), (2.62, .35, .4, 1.0, -24), (2.3, -.42, .34, .9, -10)):
        y = max(-.9, ground("Wedge", e * u, v))
        salt(salt_side, (e * u, y - .2, v), (w, h - y * .8, w), 0, roll * e)

# ---- the Greenwood: the knotted shoots ---------------------------------------------------------------------------------------------
random.seed(37)
SHOOT = [lin(h) for h in ("93b23e", "a9c64c", "7f9f38", "b8d060")]
OLD, PALE = [lin(h) for h in ("6f4a36", "85503c", "5f4232")], lin("efe0a8")
BUSH = [lin(h) for h in ("7f9a3c", "9db348", "b9c855", "66823a")]
BUD = lin("fbf6ea")


def shoot(module, points, r0, r1, tint, leaves=0):
    line = bend(points, 7)
    for i, (a, b) in enumerate(zip(line, line[1:])):
        t0, t1 = i / (len(line) - 1), (i + 1) / (len(line) - 1)
        tube(module, a, b, r0 + (r1 - r0) * t0, r0 + (r1 - r0) * t1, tint * (1.12 - .24 * (1 - t0)), n=6, bevel=0, ao=0, jitter=.03)
    for _ in range(leaves):
        i = random.randrange(2, len(line) - 1)
        along = (line[i] - line[i - 1]).normalized()
        out = V((random.uniform(-.4, .4), random.uniform(.2, 1), random.uniform(-1, .3))).normalized()
        leaf(module, line[i] + out * .13, out, along, .15, .5, random.choice(BUSH), back=True)


for e, name in ((-1, "WithiesLeft"), (1, "WithiesRight")):
    piece = Piece(name, (e * 2.3, 0, .1))
    for k, y in enumerate((.3, .58, .86, 1.14, 1.42, 1.7)):
        # They swing out towards whoever comes, and back into the knot: a net that is drawn tight.
        rise = (y - .95) * .55
        over = .16 * (1 if (k + (e > 0)) % 2 else -1)
        points = [(e * 2.42, y * .82 - .05, .12), (e * 1.75, y + .06 + random.uniform(-.04, .04), over), (e * 1.0, .95 + rise * 1.12, -over * .8), (e * .34, .95 + rise * .42, .04), (e * .02, .95 + rise * .2, .06)]
        shoot(piece, points, .1, .065, SHOOT[k % 4], leaves=9)
    for k in range(3):  # shoots that stand up from the root and are woven through
        u = e * (.72 + k * .5)
        shoot(piece, [(u + e * .3, -.1, .2), (u, .5, -.17), (u - e * .06, 1.0, .16), (u - e * .02, 1.55, -.13), (u + e * .1, 2.0 - k * .1, .05)], .07, .035, SHOOT[(k + 1) % 4], leaves=6)
    if e < 0:   # the knot itself, on the left half: pale, bound round, with flowers
        for k in range(5):
            a = k * pi / 2.5
            tube(piece, (-.12 + k * .06 - .03, .95 - .36, 0), (-.12 + k * .06 + .03, .95 + .36, 0), .075, .075, PALE if k % 2 else PALE * .86, n=7, bevel=.01, ao=0)
        for k in range(3):
            y = .75 + k * .2
            tube(piece, (-.24, y, 0), (.24, y + .05, 0), .125, .125, PALE * (1.05 if k == 1 else .92), n=9, bevel=.015, ao=0)
        for k in range(5):
            flower(piece, (random.uniform(-.2, .2), random.uniform(.7, 1.25), -.16), .13, up=V((random.uniform(-.3, .3), .4, -1)), tint=BUD, cup=.2, back=True)

stubs = Piece("WithiesSide")
for e in (-1, 1):   # the old roots they grow from, on both banks
    y = ground("Withies", e * 2.9, 0)
    for k in range(5):
        a = random.uniform(-1, 1)
        shoot(stubs, [(e * (2.25 + k * .1), -.2, -.55 + k * .3), (e * (2.42 + k * .05), .5 + .1 * k, -.2 + k * .12), (e * 2.62, 1.05 + .16 * k, .05), (e * (3.1 + k * .1), y * .7 + .55, .2 * a)], .17, .1, random.choice(OLD))
    lump(stubs, (e * 2.72, .72, .05), .52, OLD[0], squash=1.35, n=14, bevel=.04, ao=.4)
    lump(stubs, (e * 2.8, 1.38, .02), .36, lin("7c9038"), squash=.6, n=12, bevel=.03, ao=.2)
    for k in range(4):
        tuft(stubs, (e * random.uniform(2.35, 2.9), max(0, ground("Withies", e * 2.4, -.5)), random.uniform(-.7, -.4)), .42, 7, (BUSH[3], BUSH[1]), back=True)

cut = Piece("WithiesRest")
for k in range(11):   # what fell: pale-ended lengths and leaves beside the way
    e = -1 if k % 2 else 1
    u, v, a = e * random.uniform(1.35, 2.1), random.uniform(-.7, 1.3), random.uniform(0, pi)
    p, q = V((u - cos(a) * .22, 0, v - sin(a) * .22)), V((u + cos(a) * .22, 0, v + sin(a) * .22))
    p.y, q.y = ground("Withies", p.x, p.z) + .05, ground("Withies", q.x, q.z) + .06
    tube(cut, p, q, .05, .045, random.choice(SHOOT), n=6, bevel=0, ao=0)
    tube(cut, q, q + (q - p).normalized() * .03, .046, .04, PALE, n=6, bevel=0, ao=0)
for k in range(26):
    u, v = random.uniform(-1.9, 1.9), random.uniform(-.7, 1.5)
    leaf(cut, V((u, ground("Withies", u, v) + .025, v)), V((1, 0, 0)), V((0, .05, 1)), random.uniform(.06, .11), .5, random.choice(BUSH + [BUD]), back=True)

# ---- the Highmarch: the ram in the snow --------------------------------------------------------------------------------------------
random.seed(53)
SNOW, SNOW_BLUE, PACKED = lin("e9f0fa"), lin("9fb7e0"), lin("c3d0e8")
ICE = [lin(h) for h in ("a9d3e8", "8fc3e0", "c4e4f0")]
MASON = [lin(h) for h in ("8f8890", "7f7986", "9f9798", "767080")]
RED, RED_LIT, GOLD = lin("b03240"), lin("cf4a50"), lin("d9a850")
HIGH_ = .98


def snowball(module, at, r, squash=.86, tint=None):
    lump(module, at, r, tint or random.choice((SNOW, SNOW, SNOW.lerp(SNOW_BLUE, .25), PACKED)), squash=squash, n=13, bevel=.045, ao=.3, jitter=.04)


def drift(module, e):
    """One half of the blown and trodden snow, with a hollow round the ram."""
    for row, (y, r, many) in enumerate(((.3, .46, 5), (.88, .42, 5), (1.42, .37, 4), (1.86, .27, 3))):
        for k in range(many):
            u = (.62 if row == 1 else .3) + k * (1.9 - .5 * (row > 2)) / many
            y0 = ground("Log", e * u, .1)
            snowball(module, (e * u, y0 + y + random.uniform(-.05, .05), random.uniform(-.04, .16) + row * .05), r * random.uniform(.9, 1.1))
    for a in (-60, -20, 20, 60):     # blue ice pressed round the wood: this is where it gives
        b = radians(a)
        hull(module, [V((e * cos(b + s) * q, HIGH_ + sin(b + s) * q, v)) for s in (-.3, .3) for q in (.3, .54) for v in (-.38, -.1)], random.choice(ICE), bevel=.02, ao=0)
    for p, q in (((.5, 1.2), (.86, 1.5)), ((.86, 1.5), (.98, 1.8)), ((.54, .9), (1.0, .86)), ((1.0, .86), (1.3, 1.06)), ((.46, .66), (.72, .34))):   # cracks that run out from it
        hull(module, [V((e * c[0], c[1] + s * .015, v)) for c in (p, q) for s in (-1, 1) for v in (-.42, -.2)], ICE[1] * .8, bevel=0, ao=0, jitter=.03)


snow_left, snow_right = Piece("LogLeft", (-1.9, 0, .1)), Piece("LogRight", (1.9, 0, .1))
drift(snow_left, -1)
drift(snow_right, 1)

log = Piece("Log", (0, HIGH_, 0))
tube(log, (0, HIGH_, -1.5), (0, HIGH_, 1.0), .25, .25, TIMBER[2] * 1.25, n=12, bevel=.03, ao=.25)
tube(log, (0, HIGH_, -1.74), (0, HIGH_, -1.46), .32, .32, RED, n=14, bevel=.04, ao=.1)         # its butt: where to push
tube(log, (0, HIGH_, -1.8), (0, HIGH_, -1.74), .2, .22, GOLD, n=14, bevel=.02, ao=0)
for z in (-1.42, -.66):
    tube(log, (0, HIGH_, z - .05), (0, HIGH_, z + .05), .285, .285, IRON, n=12, bevel=.015, ao=0)
for z in (-1.14, -.94):     # two bright rings that stand outside: so far has it still to go
    tube(log, (0, HIGH_, z - .035), (0, HIGH_, z + .035), .265, .265, RED_LIT, n=12, bevel=.01, ao=0)
hull(log, [V((u, HIGH_ + h, z)) for u in (-.13, .13) for h in (.22, .3) for z in (-1.3, -.72)] + [V((0, HIGH_ + .35, -1))], SNOW, bevel=.03, ao=0)

ram_side = Piece("LogSide")
y = ground("Log", 0, -1)
for e in (-1, 1):   # the low trestle it runs on: stays, pushed to nobody's feet because it lies in the paving
    # a stone cheek on each side, up to the parapets
    for level in range(4 if e < 0 else 3):
        for k in range(3):
            u = 2.15 + k * .62
            stone(ram_side, (e * u, ground("Log", e * 2.2, 0) + .2 + level * .5, .12), (.62, .5, .85), rough=.05, chips=2, tint=random.choice(MASON), bevel=.03)
    for k in range(4):
        snowball(ram_side, (e * (2.1 + k * .5), ground("Log", e * 2.2, 0) + (2.2 if e < 0 else 1.7), .12), .3, squash=.45, tint=SNOW)
    snowball(ram_side, (e * 2.05, ground("Log", e * 2.05, -.4) + .12, -.42), .36, squash=.6)

trestle = Piece("LogStand", (0, 0, -1))
for e in (-1, 1):
    pole(trestle, (e * .42, y - .05, -1.0), (e * -.14, HIGH_ - .12, -1.0), .06, TIMBER[1])
pole(trestle, (-.3, y + .28, -1.0), (.3, y + .28, -1.0), .045, TIMBER[2])

heap = Piece("LogRest")
for e in (-1, 1):
    for k in range(9):
        u, v = e * random.uniform(1.5, 2.5), random.uniform(-.7, 1.9)
        snowball(heap, (u, ground("Log", u, v) + .06, v), random.uniform(.2, .4), squash=.6)
for k in range(16):
    u, v = random.uniform(-1.5, 1.5), random.uniform(-.8, 1.9)
    snowball(heap, (u, ground("Log", u, v) + .01, v), random.uniform(.06, .13), squash=.4)
# The ram itself, come to rest along the parapet.
a, b = V((2.35, ground("Log", 2.3, 1.2) + .3, 1.0)), V((2.62, ground("Log", 2.5, 3.4) + .34, 3.45))
tube(heap, a, b, .25, .25, TIMBER[0], n=12, bevel=.03, ao=.25)
tube(heap, a, a - (b - a).normalized() * .28, .31, .31, RED, n=14, bevel=.04, ao=.1)
snowball(heap, (2.5, b.y + .05, 3.4), .42, squash=.7)

objects = export(ROOT / "FBX", modules)
doors = [dict(door, name=name, blocks=[dict(box=b) for b in door.get("blocks", [])], hitFrom=door["hit"][0], hitTo=door["hit"][1], pieces=[dict(p, pivot=pivots["MD_" + p["model"]]) for p in door["pieces"]]) for name, door in DOORS.items()]
for door in doors:
    del door["hit"]
(ROOT / "FBX" / "doors.json").write_text(json.dumps({"doors": doors}, indent=1))
for m in modules:
    objects[m.name].location = (-m.pivot.x, -m.pivot.z, m.pivot.y)
    print("MODEL", m.name, m.tris())
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "MoveDoors.blend"))
print("DIGEST", digest(modules))
