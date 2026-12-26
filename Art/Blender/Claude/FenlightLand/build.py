"""Claude's Fenlight: a lantern town on stilts, its lagoon, and the drowned court behind the gate, as one sculpted land (D51).

Modelled toward docs/splashart/18-fenlight.png, 19-fenlight-tangle.png and docs/gameplay/fenlight/: dark timber houses with lit paper
windows under slate roofs that sweep up, violet awnings, willows and lilac, a cliff with gold pipes, and dusk over all of it.
Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder> [only=01,02] [low]]
The shape of the ground is in land.py; rock, walls and floors are ../highland.py's. Nothing of ChatGPT's Fenlight is used.

Coordinates are Unity's own (x east, y up, z north, metres) and every module is placed at the origin:
  FL_Land    the ground                                FL_Cliff   rock broken from it
  FL_Stone   everything built                          FL_Plants  trees, reeds, flowers, cloth
  FL_Light0 to 3   paper and windows: the market's, which always burn, and those that wait for a beacon
  FL_Far     the country beyond                        FL_Sky, FL_Cloud, FL_Glow (memory panes)
  FL_Water   the lagoon, drawn at height 0; the game moves it, and with it FL_Afloat (lilies, boats)
  FL_Pool    the court's water                         FL_Falls   waterfalls
  FL_Deck    never shown: the boards as a floor        FL_Rail    never shown: where nobody gets further
Pieces that move or change have their own origin: FL_Float (4 m square, its top at 0), FL_Stand and FL_Turn (a wheel, its middle at 0,
turning round z), FL_Shrine, FL_Beacon, FL_Fire, FL_Hand (the carried lantern), FL_Great (the gate's lantern, hanging from 0), FL_Gate,
FL_Reeds, FL_Leaf (the footbridge's, hinged at its north end), FL_Post (one of the court's lanterns). places.json says where they go.
"""
import json
import sys
from pathlib import Path
ROOT = Path(__file__).resolve().parent
for folder in (ROOT, ROOT.parent):
    sys.path.insert(0, str(folder))
from highland import *
import highland
import land
from land import *

random.seed(118)
mats = {n: material("FL_" + n, "ffffff") for n in ("painted", "leafy", "light0", "light1", "light2", "light3", "far", "sky", "cloud", "glow", "water", "fire", "unseen")}
ground, cliffs, stones = Module("FL_Land", mats["painted"]), Module("FL_Cliff", mats["painted"]), Module("FL_Stone", mats["painted"])
plants, far, glows = Module("FL_Plants", mats["leafy"]), Module("FL_Far", mats["far"]), Module("FL_Glow", mats["glow"])
lights = [Module(f"FL_Light{i}", mats[f"light{i}"]) for i in range(4)]
sky, clouds = Soft("FL_Sky", mats["sky"]), Soft("FL_Cloud", mats["cloud"])
lagoon, pool, falls = Module("FL_Water", mats["water"]), Module("FL_Pool", mats["water"]), Module("FL_Falls", mats["water"])
afloat, deck, rail = Module("FL_Afloat", mats["leafy"]), Module("FL_Deck", mats["unseen"]), Module("FL_Rail", mats["unseen"])
pieces = {}
def piece(name, stuff="painted"):
    pieces[name] = Module("FL_" + name, mats[stuff])
    return pieces[name]
PLACES = {"solids": [], "lamps": []}
three = lambda *p: [round(float(k), 3) for k in p]
def block(x, y, z, w, h, d, yaw=0.):
    """Something nobody walks through: a box that stands on y."""
    PLACES["solids"].append({"at": three(x, y + h / 2, z), "size": three(w, h, d), "yaw": round(float(yaw), 2)})

near = Survey(-100, 104, -40, NORTH + 3)
INSIDE, PATH = walk(near.x, near.z)
LANDS, _ = on_land(near.x, near.z)
GROUND, BOARDS = height(near.x, near.z), on_deck(near.x, near.z)
PATCH, FINE = rough(near.x, near.z, 6, 373), rough(near.x, near.z, 1.4, 377, 2)
at_ = lambda field: (lambda x, z: near.at(field, x, z))
inside_at, path_at, ground_at, patch_at, fine_at, boards_at, land_at = (at_(f) for f in (INSIDE, PATH, GROUND, PATCH, FINE, BOARDS, LANDS))
free = lambda x, z, by=0.: True

STONEWORK = [lin(h) for h in ("8b87a6", "7b7797", "9894b2", "6d698a", "837e9f")]
PAVERS = [lin(h) for h in ("a59cb4", "958ca6", "b1a8bf", "8a819c", "9d94ae")]
PLANK = [lin(h) for h in ("8a6a72", "7a5c66", "976f74", "80626c", "6e535f")]
TIMBERS = [lin(h) for h in ("54404f", "4a3847", "604a57", "6b5159")]
WALLS = [lin(h) for h in ("6d5159", "7c5d5f", "5f4853", "866a69")]
SLATE = [lin(h) for h in ("4c5b88", "435180", "576796")]
CRAG_ = [lin(h) for h in ("77759c", "8a87ab", "67668d", "9a96b6", "7f7ca2")]
MUD, MUD_WET, SLIME = lin("7d6a78"), lin("4e4560"), lin("6b7c52")
MEADOW, MEADOW_DARK = lin("6d9562"), lin("46705a")
WILLOW, LEAFY = [lin(h) for h in ("b9ca5e", "a2b850", "cfdb70", "8faa4a")], [lin(h) for h in ("4f7d58", "5f8f5e", "447052", "6d9a60")]
LILAC = [lin(h) for h in ("b58ae2", "cbaaf4", "9e72d6", "dcc4fa")]
REED, DRYREED = [lin(h) for h in ("5d8a55", "76a05c", "4c7650")], [lin(h) for h in ("c9ab62", "b08f4c", "dcc37e")]
VIOLET, VIOLET_DARK, LINEN = lin("9478c4"), lin("5d4886"), lin("eadcec")
PAPER, PAPER_DEEP, PALE = lin("ffd98a"), lin("f5a851"), lin("e0ccff")
AIR = lin("7f7fc0")
def aired(c, x, z):
    d = math.hypot(x - 2, z - 70)
    return c.lerp(AIR, 1 - math.exp(-max(0, d - 110) / 260))
settle(inside_at=inside_at, path_at=path_at, ground_at=ground_at, patch_at=patch_at, fine_at=fine_at, built_at=land_at, free=free, aired=aired, near=near,
       cliffs=cliffs, stones=stones, plants=plants, lights=lights[0], far=far, clouds=clouds,
       CRAG=CRAG_, WARM=lin("9b8ba6"), DEEP=lin("3c3a66"), SNOW=MEADOW, SNOW_BLUE=MEADOW_DARK,
       PACKED=lin("8d8199"), GROUT=lin("5b5474"), MIST=lin("8f8ecb"), PAVE=PAVERS, MASON=STONEWORK, TILE=SLATE, CRIMSON=VIOLET, CRIMSON_DARK=VIOLET_DARK)
bedrock, distant = highland.bedrock, highland.distant
masons = lambda tints: settle(MASON=tints)

def quarter(x, z):
    """Whose beacon lights a lantern here: 0 always, 1 the net yard's, 2 the sluice's, 3 the gate's."""
    if z > 113 or z > 104 and x < 30:
        return 3
    if z > 56:
        return 2
    return 1 if x < -9 and z > 8 else 0

# ---- the ground --------------------------------------------------------------------------------------------------------------

def lay_ground():
    xs, zs = spread((-100, -62, 1.75), (-62, 66, .5), (66, 104, 1.75)), spread((-40, -14, 2), (-14, 204, .5), (204, NORTH + 2, 1))
    x, z = np.meshgrid(xs, zs)
    inside, path = on_land(x, z)
    step = np.minimum(np.gradient(xs)[None, :], np.gradient(zs)[:, None])
    loose, rng = np.where(inside < -.7, .3, 0) * step, np.random.default_rng(118)
    x, z = x + rng.uniform(-1, 1, x.shape) * loose, z + rng.uniform(-1, 1, x.shape) * loose
    y, (inside, path), out, hollow = height(x.ravel(), z.ravel()).reshape(x.shape), on_land(x, z), shore_at(x, z), bowl_at(x, z)
    n, m, index, points, faces, colors = len(xs), len(zs), {}, [], [], []
    def corner(k, i):
        if (k, i) not in index:
            index[k, i] = len(points)
            points.append(V((x[k, i], y[k, i], z[k, i])))
        return index[k, i]
    def paint(k, i, up, tone):
        px, py, pz, w = x[k, i], y[k, i], z[k, i], inside[k, i]
        bit = fine_at(px, pz)
        if py < .3 and hollow[k, i] < 0:
            c = MUD.lerp(MUD_WET, clamp(.25 - patch_at(px, pz) * .9 - bit * .5 + (LOW + .5 - py) * .8))
            c = c.lerp(SLIME, clamp(1.6 * (noise.noise(V((px * .13, 3, pz * .13))) + .05) + bit * .4, 0, .65))
            return c * tone                                            # between the two heights of the water
        if up < .72 and w < .1:
            c = rock_at(px, py, pz, bit)
            return c.lerp(SLIME, clamp((1.2 - py) * .5, 0, .6)) * tone
        c = MEADOW.lerp(MEADOW_DARK, clamp(.4 + patch_at(px, pz) * .8 - bit * .3))
        if w > -.3:
            return c.lerp(highland.GROUT, clamp((w + .3) * 2 + bit * .3, 0, .9)) * (.8 + .2 * tone)
        return c * tone
    for k in range(m - 1):
        for i in range(n - 1):
            ring = [(k, i), (k + 1, i), (k + 1, i + 1), (k, i + 1)]
            if max(y[q] for q in ring) < LOW - 1.1:
                continue                                               # too deep to be seen
            flat = abs(y[ring[0]] - y[ring[2]]) <= abs(y[ring[1]] - y[ring[3]])
            for tri in ((0, 1, 2), (0, 2, 3)) if flat else ((0, 1, 3), (1, 2, 3)):
                q = [ring[t] for t in tri]
                a, b, c = (V((x[p], y[p], z[p])) for p in q)
                normal = (b - a).cross(c - a).normalized()
                tone = .8 + .2 * max(0, normal.dot(SUN)) + random.uniform(-.025, .025) * (1 if normal.y > .7 else 2.4)
                faces.append([corner(*p) for p in q])
                colors.append([paint(*p, normal.y, tone) for p in q])
    ground.add(points, faces, colors)
lay_ground()

gx, gz = np.arange(-60, 62, .25), np.arange(-10, 206, .25)
EDGE = contour(walk(*np.meshgrid(gx, gz))[0] + .06, gx, gz)
# Where the edge is open: at the missing boards, and where the floats begin and end.
OPEN = [((35.4, 102.8), 2.7), ((10.6, 127.6), 2.6)]
opened = lambda x, z, by=0.: float(gap_in(np.array(x), np.array(z))) > -.45 - by or any(math.hypot(x - p, z - q) < r + by for (p, q), r in OPEN)
for a, b in EDGE:
    mx, mz = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2
    if opened(mx, mz) or path_at(mx, mz) < -.7:
        continue                                                       # the mud holds nobody back
    low = min(path_at(*a), path_at(*b))
    points = [V((p[0], low + h, p[1])) for p in (a, b) for h in (-1.4, 4.2)]
    rail.add(points, [[0, 1, 3, 2]], [WHITE])
    rail.add(points, [[2, 3, 1, 0]], [WHITE])

# ---- rock -------------------------------------------------------------------------------------------------------------------------

wild = lambda x, z: ground_at(x, z) > .4 and z > 92
crags(-96, 100, 90, NORTH, .6, 40, height, ground_at, inside_at, wild, bedrock)
placed, tries = 0, 0
while placed < 150 and tries < 24000:
    tries += 1
    x, z = random.uniform(-64, 68), random.uniform(-16, 206)
    h, w = ground_at(x, z), inside_at(x, z)
    r = random.uniform(.3, .9) if random.random() < .75 else random.uniform(1., 2.)
    if h < LOW - .4 or w > -r - .25 or hides(x, z, h + r * 1.2) or max(abs(ground_at(x + 1, z) - h), abs(ground_at(x, z + 1) - h)) > 1.1:
        continue
    rock((x, h + r * .25, z), (r * 2, r * random.uniform(1.2, 1.8), r * random.uniform(1.4, 2)), random.uniform(0, 180), random.uniform(-14, 14), random.uniform(-14, 14), n=12, bevel=.05)
    placed += 1

# ---- water ------------------------------------------------------------------------------------------------------------------------

def surface(module, x0, x1, z0, z1, step, wanted, y, foam):
    """Still water. Vertex red is foam, green how fast it runs; uvs are metres."""
    xs, zs, keep = np.arange(x0, x1 + .01, step), np.arange(z0, z1 + .01, step), {}
    points, faces, colors, uvs = [], [], [], []
    def corner(i, k):
        if (i, k) not in keep:
            keep[i, k] = len(points)
            points.append(V((xs[i], y, zs[k]))); uvs.append((xs[i], -zs[k]))
        return keep[i, k]
    for k in range(len(zs) - 1):
        for i in range(len(xs) - 1):
            ring = [(i, k), (i, k + 1), (i + 1, k + 1), (i + 1, k)]
            if any(wanted(xs[a], zs[b]) for a, b in ring):
                faces.append([corner(*q) for q in ring])
                colors.append([V((foam(xs[a], zs[b]), 0, 0)) for a, b in ring])
    module.add(points, faces, colors, uvs)
hollow_at = lambda x, z: float(bowl_at(np.array(x), np.array(z)))
surface(lagoon, -68, 70, -110, 144, 2., lambda x, z: z < -36 or ground_at(clamp(x, -99, 103), z) < HIGH + .4 and (hollow_at(x, z) < -1 or z < 141.5), 0., lambda x, z: 0.)
surface(pool, -36, 40, 141, 204, 1., lambda x, z: hollow_at(x, z) > -8 and ground_at(x, z) < COURT_WATER + .5 and z > 144.5, COURT_WATER, lambda x, z: clamp(.42 - abs(ground_at(x, z) - COURT_WATER) * 2.2, 0, .38) if (math.hypot(x - MIDDLE[0], z - MIDDLE[1]) > 15.6 and ground_at(x, z) > -.3 and inside_at(x, z) < -.25) else 0.)

def waterfall(x, z, wide, top, foot, out=.5):
    """Water that comes down the cliff in front of (x, z)."""
    rows = [[V((x + e * wide / 2 * (1 + .25 * t), top + (foot - top) * t, z - out * (.2 + 2.2 * t ** .5))) for e in (-1, -.4, .3, 1)] for t in np.linspace(0, 1, 9)]
    n, points, faces, colors, uvs = 4, [p for r in rows for p in r], [], [], []
    for k, r in enumerate(rows):
        uvs += [((p - r[0]).length, k * (top - foot) / 8) for p in r]
    for k in range(8):
        for i in range(3):
            f = [k * n + i, k * n + i + 1, (k + 1) * n + i + 1, (k + 1) * n + i]
            faces += [f, f[::-1]]; colors += [V((.35 + .5 * (k > 5), 1, 0))] * 2
    falls.add(points, faces, colors, uvs)
    for _ in range(9):
        lump(clouds, (x + random.uniform(-.7, .7) * wide, foot + random.uniform(-.1, .3), z - out * 2.4 - random.uniform(0, .8)), random.uniform(.35, .8), lin("e4e8ff"), squash=.6, n=9, bevel=0, ao=.1)

# ---- boards on piles ----------------------------------------------------------------------------------------------------------------

BEAM_DROP = .34
def pile(x, z, top, r=.17, foot=None, cap=False):
    """A post that stands in the lagoon: weed up to the high water, a stone sleeve round the thick ones."""
    y = ground_at(x, z) - .5 if foot is None else foot
    tube(stones, (x, y, z), (x, HIGH + .12, z), r * 1.12, r * 1.05, TIMBERS[1].lerp(SLIME, .55), n=8, bevel=0, ao=.5)
    tube(stones, (x, HIGH + .1, z), (x, top, z), r, r * .94, random.choice(TIMBERS), n=8, bevel=.02)
    if cap:
        lump(stones, (x, top + .02, z), r * 1.25, GOLD, squash=.5, n=8, bevel=0, ao=0)

def plank(x, z, long, deep, yaw):
    up = random.uniform(-.012, .012)
    box(stones, (x, DECK - .04 + up, z), (long, .1, deep), yaw + random.uniform(-.6, .6), tint=random.choice(PLANK) * random.uniform(.92, 1.08), bevel=.018, ao=.1, jitter=.04)

def floor(points):
    points = [V(p) for p in points]
    if (points[1] - points[0]).cross(points[2] - points[0]).y < 0:
        points = points[::-1]
    deck.add(points, [list(range(len(points)))], [WHITE])

leaf_in = lambda x, z: math.hypot(x - BRIDGE[0][0], z - BRIDGE[0][1]) < BRIDGE[1]
missing = lambda x, z: float(gap_in(np.array(x), np.array(z))) > 0 or leaf_in(x, z)
def rails_for(line_, every=2.6):
    """Posts and slack ropes along an edge, wherever nothing else is joined to it."""
    last, since = None, every
    for (x, z, ox, oz), (x1, z1, *_ ) in zip(line_[:-1], line_[1:]):
        since += math.hypot(x1 - x, z1 - z)
        shut = inside_at(x + ox * .7, z + oz * .7) < -.25 and not opened(x, z) and not leaf_in(x, z) and land_at(x, z) < .5
        if not shut:
            last = None
            continue
        if since < every and last is not None:
            continue
        px, pz = x + ox * .02, z + oz * .02
        pile(px, pz, DECK + .92, .13, cap=random.random() < .4)
        if last is not None:
            for h in (.5, .84):
                rope((last[0], DECK + h, last[1]), (px, DECK + h, pz), .09, .035, 4)
        last, since = (px, pz), 0.

on_disc = lambda x, z: any(math.hypot(x - p, z - q) < r + .1 for (p, q), r in DECK_DISCS)
def boards(nodes):
    line, since, posts = curve(nodes, .14), 9., 9.
    for p, q in zip(line[:-1], line[1:]):
        size = math.hypot(q[0] - p[0], q[1] - p[1])
        since, posts = since + size, posts + size
        yaw = degrees(math.atan2(q[0] - p[0], q[1] - p[1]))
        if missing(p[0], p[1]) or land_at(p[0], p[1]) > .35 or on_disc(p[0], p[1]):
            continue
        if since > .43:
            plank(p[0], p[1], p[3] * 2 + random.uniform(-.1, .22), .4, yaw)
            since = 0.
        if posts > 3.1:
            posts = 0.
            for side in (-1, 1):
                x, z = beside(p, q, p[3] * .82, side)
                pile(x, z, DECK - .1, .2)
            a, b = beside(p, q, p[3], -1), beside(p, q, p[3], 1)
            box(stones, ((a[0] + b[0]) / 2, DECK - .26, (a[1] + b[1]) / 2), (p[3] * 2 + .3, .24, .26), yaw, tint=random.choice(TIMBERS), bevel=.02)
    for side in (-1, 1):
        edge = []
        for p, q in zip(line[:-1], line[1:]):
            x, z = beside(p, q, p[3], side)
            size = math.hypot(x - p[0], z - p[1]) or 1
            edge.append((x, z, (x - p[0]) / size, (z - p[1]) / size))
        for a, b in zip(edge[::5], edge[5::5]):
            if not missing((a[0] + b[0]) / 2, (a[1] + b[1]) / 2) and not missing(a[0], a[1]) and land_at(a[0], a[1]) < .4 and not on_disc((a[0] + b[0]) / 2, (a[1] + b[1]) / 2):
                box(stones, ((a[0] + b[0]) / 2 - a[2] * .06, DECK - .16, (a[1] + b[1]) / 2 - a[3] * .06), (.14, .26, math.hypot(a[0] - b[0], a[1] - b[1]) + .06), degrees(math.atan2(b[0] - a[0], b[1] - a[1])), tint=TIMBERS[3], bevel=.02)
        rails_for(edge)
    line = curve(nodes, .35)
    for p, q, r in zip(line[:-2], line[1:-1], line[2:]):
        if missing((p[0] + q[0]) / 2, (p[1] + q[1]) / 2):
            continue
        a, b, c, d = beside(p, q, p[3] + .1, 1), beside(q, r, q[3] + .1, 1), beside(q, r, q[3] + .1, -1), beside(p, q, p[3] + .1, -1)
        floor([(k[0], DECK, k[1]) for k in (a, b, c, d)])

def platform(x, z, r, turn):
    """A round deck: boards side by side."""
    c, s = cos(radians(turn)), sin(radians(turn))
    for o in np.arange(-r + .2, r, .43):
        half = math.sqrt(max(0, r * r - o * o))
        cuts = [-half] + ([random.uniform(-.3, .3) * half] if half > 2 else []) + [half]
        for a, b in zip(cuts, cuts[1:]):
            m = (a + b) / 2
            plank(x + c * m + s * o, z - s * m + c * o, b - a - .04, .4, turn)
    ring = circle(x, z, r)
    rails_for([(p, q, (p - x) / r, (q - z) / r) for p, q in ring])
    for a in np.arange(0, 2 * pi, 1.9 / r):
        pile(x + cos(a) * r * .8, z + sin(a) * r * .8, DECK - .1, .2)
    for (ax, az), (bx, bz) in zip(ring[::2], ring[2::2]):
        if inside_at((ax + bx) / 2 + (ax - x) / r * .6, (az + bz) / 2 + (az - z) / r * .6) < 0:
            box(stones, ((ax + bx) / 2, DECK - .18, (az + bz) / 2), (.16, .3, math.hypot(ax - bx, az - bz) + .08), degrees(math.atan2(bx - ax, bz - az)), tint=TIMBERS[3], bevel=.02)
    floor([(p, DECK, q) for p, q in circle(x, z, r + .1)[:-1]])
for nodes in (ROAD, BROKEN, BOATS, FOOTWAY, WEST_ARM, EAST_ARM):
    boards(nodes)
for ((x, z), r), turn in zip(DECK_DISCS, (30, 0, 90, 8)):
    platform(x, z, r, turn)
# Splintered ends beside the gaps.
for (x, z), long, wide, way in GAPS:
    c, s = cos(radians(way)), sin(radians(way))
    for e in (-1, 1):
        for _ in range(6):
            o, back = random.uniform(-2.3, 2.3), long + random.uniform(-.35, .25)
            box(stones, (x + c * back * e - s * o, DECK - .1 - random.uniform(0, .1), z + s * back * e + c * o), (random.uniform(.6, 1.2), .08, .3), 90 - way + 90 + random.uniform(-14, 14), pitch=random.uniform(-6, 6), roll=random.uniform(4, 16) * e, tint=random.choice(PLANK) * .85, bevel=.015)
        pile(x + c * .9 * e - s * 1.6 * e, z + s * .9 * e + c * 1.6 * e, DECK - random.uniform(.5, 1.1), .2)

settle(SNOW=lin("86a088"), SNOW_BLUE=lin("6d8580"))                      # moss on the walls' caps, thinner than a meadow

# ---- quays and paving ------------------------------------------------------------------------------------------------------------------

for x, z, r in ((0, 0, 7.2), (12, 30, 10.5), (2, 131, 9.2), (-1, 197.6, 4.4)):
    road([(x + cos(t) * r, z + sin(t) * r) for t in np.linspace(0, 2 * pi, 21)[:-1]], random.uniform(0, 1), (.6, 1.8), keep=-.7)
def planked(x, z, r, turn):
    """Boards laid on an islet."""
    c, s = cos(radians(turn)), sin(radians(turn))
    for o in np.arange(-r + .4, r - .2, .47):
        half, a = math.sqrt(max(0, r * r - o * o)) - .3, 0
        a = -half
        while a < half - .3:
            b = min(half, a + random.uniform(2.2, 4.2))
            m = (a + b) / 2
            box(stones, (x + c * m + s * o, DECK + .02 + random.uniform(-.012, .012), z - s * m + c * o), (b - a - .04, .1, .44), turn, tint=random.choice(PLANK) * random.uniform(.92, 1.08), bevel=.018, ao=.1, jitter=.04)
            a = b
planked(-36, 44, 9.4, 14); planked(14, 94, 9.1, 90)
for nodes in (DOWN, UP, THROUGH, ONWARD):
    steps(nodes)
for (x, z), r, turn in (((0, 0), 7.2, 0), ((12, 30), 10.5, 0), ((-36, 44), 9.5, 0), ((14, 94), 9.2, 0), ((2, 131), 9.2, 0)):
    masonry(circle(x, z, r), 9, parapet=.4, gap=4.4, lamps=0)
for nodes in (DOWN, UP):
    for line in sides(nodes):
        masonry(line, 5, parapet=.4, gap=4.4, lamps=0)
for nodes in (THROUGH, ONWARD):
    for line in sides(nodes):
        masonry(line, 5, parapet=.6, gap=4.6, lamps=0)
masonry(circle(-1, 197.6, 4.4), 5, parapet=.6, gap=4., lamps=0)

# The road in the bed: old flags, half under the mud.
for line in (curve(BEDWAY),):
    for p, q in zip(line[:-1:2], line[2::2]):
        for _ in range(3):
            o = random.uniform(-.8, .8) * p[3]
            x, z = beside(p, q, o, 1)
            if noise.noise(V((x * .3, 2, z * .3))) > .12:
                continue
            w = random.uniform(.6, 1.3)
            stone(stones, (x, path_at(x, z) - .05, z), (w, .16, w * random.uniform(.6, 1)), random.uniform(0, 90), rough=.06, chips=2, tint=random.choice(PAVERS).lerp(MUD_WET, random.uniform(.2, .6)), bevel=.03, ao=.05)

# ---- lanterns -----------------------------------------------------------------------------------------------------------------------------

def paper(x, y, z, s=1., q=0, into=None, trim=None, listed=True, reach=6.):
    """A paper lantern hanging from (x, y, z)."""
    m, t = into or lights[q], trim or stones
    prof = [(0, .16), (.1, .27), (.3, .33), (.5, .33), (.68, .27), (.76, .16)]
    n = 10
    rows = [[V((x + cos(a) * r * s, y - (.14 + h) * s, z + sin(a) * r * s)) for a in np.linspace(0, 2 * pi, n + 1)] for h, r in prof]
    sheet(m, rows, lambda p: PAPER.lerp(PAPER_DEEP, clamp(abs((y - p.y) / s - .52) * 1.7)), lambda c: V((c.x - x, 0, c.z - z)))
    for h, r in ((.12, .18), (.9, .17)):
        tube(t, (x, y - h * s, z), (x, y - (h + .07) * s, z), r * s, r * s, GOLD, n=n, bevel=0, ao=0)
    for a in np.linspace(0, 2 * pi, 6)[:-1]:
        tube(t, (x + cos(a) * .335 * s, y - .42 * s, z + sin(a) * .335 * s), (x + cos(a) * .335 * s, y - .7 * s, z + sin(a) * .335 * s), .018 * s, .018 * s, TIMBERS[1], n=4, bevel=0, ao=0)
    tube(t, (x, y, z), (x, y - .14 * s, z), .02 * s, .02 * s, TIMBERS[1], n=4, bevel=0, ao=0)
    if listed:
        PLACES["lamps"].append({"at": three(x, y - .5 * s, z), "reach": reach, "quarter": q})

def lantern_post(x, z, side=1, y=None, tall=2.7, q=None, reach=7.):
    y = path_at(x, z) if y is None else y
    q = quarter(x, z) if q is None else q
    tube(stones, (x, y - .3, z), (x, y + tall, z), .1, .085, TIMBERS[3], n=7, bevel=.02)
    box(stones, (x, y + .1, z), (.36, .3, .36), tint=TIMBERS[0], bevel=.04)
    box(stones, (x + side * .42, y + tall - .1, z), (1.2, .1, .12), tint=TIMBERS[3], bevel=.02)
    tube(stones, (x, y + tall - .6, z), (x + side * .45, y + tall - .15, z), .035, .035, GOLD, n=5, bevel=0, ao=0)
    lump(stones, (x, y + tall + .06, z), .12, GOLD, squash=.8, n=7, bevel=0, ao=0)
    paper(x + side * .84, y + tall - .15, z, 1.15, q, reach=reach)
for x, z, side in ((-5.2, 3.8, 1), (5., 4.6, -1), (3.4, 13.4, 1), (4.6, 21.4, 1), (20.4, 25, -1), (3.4, 27, 1), (-1.2, 40.4, 1), (-14.8, 40.2, -1), (-29.2, 38.2, -1), (-43.4, 40.4, 1), (-42.6, 49.4, 1), (-30, 50.6, -1),
                   (-15.4, 4.4, 1), (-26.2, 16.2, 1), (-35.2, 29, 1), (23.6, 46.4, -1), (31.2, 54, -1), (29.6, 65.6, -1), (24.4, 80, -1), (6.8, 99.6, 1), (21.2, 99, -1), (-1.6, 102.4, 1), (-10.4, 97.4, 1), (27.6, 100.6, 1), (38, 95.6, -1),
                   (-5, 135, 1), (8.8, 135.6, -1), (-6, 126.6, 1), (5.6, 123.4, -1)):
    lantern_post(x, z, side)

# ---- the town ------------------------------------------------------------------------------------------------------------------------------

def awning(x, y, z, w, out, tint=VIOLET, stripes=True):
    """Cloth on a slant toward the camera, with a scalloped hem."""
    phase = random.uniform(0, 6)
    rows = [[V((x + (u - .5) * w * (1 + .06 * v), y - .62 * v - .1 * sin(pi * u * 1.0) * v, z - out * v + .05 * sin(phase + u * 9) * v)) for u in np.linspace(0, 1, 9)] for v in np.linspace(0, 1, 5)]
    hem = [[p for p in rows[-1]], [p - V((0, .26 if i % 2 else .16, 0)) for i, p in enumerate(rows[-1])]]
    dye = lambda p: (LINEN if stripes and int((p.x - x + w) / (w / 7)) % 2 else tint)
    sheet(plants, rows, dye, lambda c: V((0, 1, -.4)))
    sheet(plants, rows, lambda p: dye(p) * .6, lambda c: V((0, -1, .4)))
    sheet(plants, hem, lambda p: tint * .85, lambda c: V((0, 0, -1)))
    sheet(plants, hem, lambda p: tint * .6, lambda c: V((0, 0, 1)))

def panes(x, y, z, w, h, q, bars=3):
    """A paper window that faces the camera."""
    box(lights[q], (x, y, z - .03), (w, h, .08), tint=PAPER.lerp(PAPER_DEEP, random.uniform(0, .5)), bevel=0, ao=.25, jitter=.03)
    for k in range(bars):
        box(stones, (x - w / 2 + (k + 1) * w / (bars + 1), y, z - .09), (.05, h, .05), tint=TIMBERS[1], bevel=0, ao=0)
    box(stones, (x, y + h * .12, z - .09), (w, .05, .05), tint=TIMBERS[1], bevel=0, ao=0)
    for sy in (-1, 1):
        box(stones, (x, y + sy * (h / 2 + .05), z - .06), (w + .24, .12, .16), tint=TIMBERS[2], bevel=.015, ao=0)
    for sx in (-1, 1):
        box(stones, (x + sx * (w / 2 + .05), y, z - .06), (.12, h, .14), tint=TIMBERS[2], bevel=.015, ao=0)

def stilt_house(x, z, w, d, h, floors=1, y=None, piles=True):
    """A timber house of the lagoon. Its front looks at the camera."""
    q, y = quarter(x, z), 1.35 + random.uniform(-.15, .5) if y is None else y
    if piles:
        for px in np.linspace(-w / 2, w / 2, max(2, int(w / 2.2) + 1)):
            for pz in (-d / 2 - .5, d / 2):
                pile(x + px, z + pz, y - .1, .2)
    box(stones, (x, y - .12, z - .35), (w + 1.3, .24, d + 1.7), tint=random.choice(TIMBERS), bevel=.03, ao=.3)
    for k in range(int((w + 1.2) / .5)):
        box(stones, (x - w / 2 - .4 + k * .5, y + .02, z - d / 2 - .72), (.46, .06, .86), tint=random.choice(PLANK), bevel=0, ao=0)
    base, wide, deep = y, w, d
    for level in range(floors):
        wall_ = random.choice(WALLS)
        box(stones, (x, base + h / 2, z), (wide, h, deep), tint=wall_, bevel=.03, ao=.35, jitter=.03)
        for sx in (-1, 1):
            box(stones, (x + sx * (wide / 2 - .06), base + h / 2, z - deep / 2 + .04), (.24, h, .24), tint=TIMBERS[2], bevel=.02, ao=.1)
        for sy in (.02, .5, .97):
            box(stones, (x, base + h * sy, z - deep / 2 - .02), (wide, .14, .12), tint=TIMBERS[2], bevel=.015, ao=0)
        n = max(1, int(wide / 1.75))
        door = random.randrange(n) if level == 0 else -1
        for k in range(n):
            cx = x - wide / 2 + (k + .5) * wide / n
            if k == door:
                panes(cx, base + h * .42, z - deep / 2, .95, h * .78, q, 2)
            else:
                panes(cx, base + h * .66, z - deep / 2, min(1.25, wide / n - .4), h * .42, q)
        if level < floors - 1:
            roof(stones, (x, base + h, z), wide, deep, .5, .6, .16, wide / 2 - .2, steps_=3, sides=3, snow=9, tints=SLATE, eave=TIMBERS[1])
            base, wide, deep = base + h + .22, wide * .78, deep * .8
        else:
            roof(stones, (x, base + h, z), wide, deep, min(wide, deep) * .5, .75, .34, max(.1, (wide - deep) / 2 + .3), steps_=6, sides=5, snow=9, tints=SLATE, eave=TIMBERS[1])
    if random.random() < .6:
        awning(x + random.uniform(-.1, .1) * w, y + h * .84, z - d / 2 - .06, w * random.uniform(.5, .8), 1.35, random.choice((VIOLET, VIOLET, lin("7f6ab4"), lin("a888cf"))), random.random() < .4)
    side = random.choice((-1, 1))
    paper(x + side * (w / 2 + .32), y + h * .92, z - d / 2 - .4, 1.05, q, reach=6.5)

# The campaign's camera looks north, 29 degrees down, from 18 m south of the party: whatever stands higher than that line hides somebody.
SEEN = np.stack(np.meshgrid(np.arange(-46, 46, 1.), np.arange(-4, 142, 1.)), -1).reshape(-1, 2)
_in, _y = walk(SEEN[:, 0], SEEN[:, 1])
SEEN, SEEN_Y = SEEN[_in > .4], _y[_in > .4]
SEEN, SEEN_Y = np.concatenate([SEEN, [f[0] for f in FLOATS]]), np.concatenate([SEEN_Y, [HIGH + .3] * len(FLOATS)])
def veils(x, z, w, d, eave, top):
    """How many square metres of the way a house hides from the camera."""
    aside, back = np.abs(SEEN[:, 0] - x) < w / 2 + .9, SEEN[:, 1] - z
    ridge = (back > 0) & (back < 21) & (SEEN_Y + 1. + .554 * back < top)
    front = (back > d / 2) & (back < 21) & (SEEN_Y + 1. + .554 * (back - d / 2 - .7) < eave)
    return int((aside & (ridge | front)).sum())

homes = []
def settle_in(x, z, w, d, h, floors=1, y=None, force=False, piles=True):
    top = (y or 1.6) + h * floors + min(w, d) * .5
    edge = max(inside_at(x + sx * (w * .5 + .8), z + sz * (d * .5 + .9)) for sx in (-1, 0, 1) for sz in (-1, 0, 1))
    if edge > -.5 or any(abs(x - p) < (w + s) / 2 + 1. and abs(z - r) < (d + t) / 2 + 1.7 for p, r, s, t in homes):
        return False
    if not force and veils(x, z, w, d, (y or 1.6) + h * floors + .3, top) > 2:
        return False
    homes.append((x, z, w, d))
    stilt_house(x, z, w, d, h, floors, y, piles)
    return True
tries = 0
while tries < 26000 and len(homes) < 62:
    tries += 1
    zone = random.choice(((-52, -10, 77, 116), (-52, -10, 77, 116), (-52, -42, 4, 74), (42, 54, 8, 112), (42, 54, 60, 112), (-14, 6, 106, 124), (-9, 9, 42, 55), (34, 44, 22, 90), (-26, -12, 46, 60)))
    x, z = random.uniform(*zone[:2]), random.uniform(*zone[2:])
    if ground_at(x, z) > .3 or float(shore_at(np.array(x), np.array(z))) > -2:
        continue
    settle_in(x, z, random.uniform(3.8, 7.2), random.uniform(3.4, 4.6), random.uniform(2.3, 2.8), random.choice((1, 1, 2, 2)) if z > 74 else random.choice((1, 1, 1, 2)))
print("[land] stilt houses", len(homes))

# Small walks between the houses, for people who are not here tonight.
def pier(a, b, w=1.5):
    a, b = V((a[0], 0, a[1])), V((b[0], 0, b[1]))
    d = b - a
    n, yaw = int(d.length / .5), degrees(math.atan2(d.x, d.z))
    for k in range(n):
        c = a.lerp(b, (k + .5) / n)
        if inside_at(c.x, c.z) > -.5:
            return
        box(stones, (c.x, 1.28, c.z), (w, .08, .46), yaw + random.uniform(-1, 1), tint=random.choice(PLANK), bevel=0, ao=0)
        if k % 6 == 0:
            for e in (-1, 1):
                pile(c.x + d.normalized().z * e * w * .45, c.z - d.normalized().x * e * w * .45, 1.95 if k % 12 == 0 else 1.2, .12)
for i, (x, z, w, d) in enumerate(homes):
    near_ = sorted((h for h in homes if h is not homes[i] and h[1] >= z - 1), key=lambda h: math.hypot(h[0] - x, h[1] - z))[:1]
    for p, q, s, t in near_:
        if math.hypot(p - x, q - z) < 15 and z > 60:
            pier((x + (w / 2 + .3) * (1 if p > x else -1), z - d / 2 - .8), (p, q - t / 2 - .8))

# ---- the market -----------------------------------------------------------------------------------------------------------------------------

def basket(x, y, z, r, fill):
    tube(stones, (x, y, z), (x, y + r * .9, z), r * .78, r, random.choice(DRYREED) * .8, n=10, bevel=.02, ao=.3)
    for _ in range(9):
        a, q = random.uniform(0, 6.3), random.uniform(0, .72) * r
        lump(stones, (x + cos(a) * q, y + r * .95 + random.uniform(-.03, .06), z + sin(a) * q), r * .24, fill * random.uniform(.9, 1.1), squash=.9, n=6, bevel=0, ao=.1)
def stall(x, z, w, tint, wares):
    y = DECK + .03
    for sx in (-1, 1):
        for sz, tall in ((-.8, 2.1), (1., 2.9)):
            tube(stones, (x + sx * w / 2, y - .1, z + sz), (x + sx * w / 2, y + tall, z + sz), .07, .06, TIMBERS[3], n=6, bevel=0)
    box(stones, (x, y + .45, z + .1), (w - .3, .9, .9), tint=random.choice(WALLS), bevel=.03, ao=.3)
    box(stones, (x, y + .94, z + .1), (w - .1, .1, 1.1), tint=PLANK[2], bevel=.02, ao=0)
    rows = [[V((x + (u - .5) * (w + .7), y + 3.02 - .95 * v - .12 * sin(pi * u), z + 1.1 - 2.5 * v)) for u in np.linspace(0, 1, 9)] for v in np.linspace(0, 1, 5)]
    dye = lambda p: LINEN if int((p.x - x + w) / (w / 6)) % 2 else tint
    sheet(plants, rows, dye, lambda c: V((0, 1, -.3))); sheet(plants, rows, lambda p: dye(p) * .6, lambda c: V((0, -1, .3)))
    for k in range(int(w / .8)):
        basket(x - w / 2 + .55 + k * .8, y + .98, z + .05, .3, random.choice(wares))
    for k in range(3):
        lump(stones, (x + w / 2 + .5 + .1 * k, y + .28, z + .3 + k * .55), .42, LINEN * .85, squash=.75, n=11, bevel=.03, ao=.35)
    for sx in (-1, 1):
        paper(x + sx * (w / 2 - .25), y + 2.05, z - 1.15, .95, 0, reach=6.)
    block(x, DECK - .2, z + .2, w + .2, 3., 1.7)
FRUIT = [lin(h) for h in ("e08a4a", "d9b64e", "8bae58", "c86a72", "efe2d0")]
stall(12., 38.4, 3.8, VIOLET, FRUIT); stall(6.4, 36., 3., lin("7f6ab4"), FRUIT[2:]); stall(17.4, 36.4, 2.8, lin("a888cf"), FRUIT[:3]); stall(19.8, 30.4, 2.6, VIOLET, FRUIT[1:])
for x, z, r in ((3.6, 31.4, .5), (4.2, 32.4, .42), (20.6, 27.2, .45), (18.4, 22.8, .5), (-4.8, -3.2, .5), (5.4, -2.4, .45)):
    basket(x, DECK + .02, z, r, random.choice(FRUIT))

IRON_BAND = lin("343648")
IRON_RIVET = lin("5c6078")
def crate(x, y, z, w, yaw):
    """Crafted dock shipping crate: recessed horizontal planks, overhanging beveled planked lid, corner posts & forged iron straps."""
    put = frame((x, y, z), yaw)
    body_h = w * .92
    inner = w * .88
    # Recessed horizontal planked core (4 stacked slats with crisp tonal variation and bevelled plank seams).
    planks = 4
    ph = (body_h - .06) / planks
    for k in range(planks):
        py = .03 + (k + .5) * ph
        tint = PLANK[k % len(PLANK)] * random.uniform(.90, 1.07)
        box(stones, put(V((0, py, 0))), (inner, ph - .016, inner), yaw, tint=tint, bevel=.012, ao=.28)
    # Proud vertical corner stiles framing all 4 faces.
    stile = max(.085, w * .115)
    off = w * .5 - stile * .44
    for sx in (-1, 1):
        for sz in (-1, 1):
            box(stones, put(V((sx * off, body_h * .5, sz * off))), (stile, body_h, stile), yaw, tint=TIMBERS[2], bevel=0, ao=.2)
    # Horizontal top & bottom frame rails on all 4 sides.
    rail_h = max(.075, w * .10)
    rail_t = max(.045, w * .055)
    for ry in (rail_h * .55, body_h - rail_h * .55):
        for sz in (-1, 1):
            box(stones, put(V((0, ry, sz * (w * .5 - rail_t * .32)))), (w * .98, rail_h, rail_t), yaw, tint=TIMBERS[3], bevel=0, ao=.12)
        for sx in (-1, 1):
            box(stones, put(V((sx * (w * .5 - rail_t * .32), ry, 0))), (rail_t, rail_h, w * .98), yaw, tint=TIMBERS[3], bevel=0, ao=.12)
    # Recessed diagonal timber brace across front and back panels.
    diag = (w * .74, max(.06, w * .085), rail_t * .75)
    for sz in (-1, 1):
        box(stones, put(V((0, body_h * .5, sz * (inner * .5 + .012)))), diag, yaw, roll=34 * sz, tint=TIMBERS[0], bevel=0, ao=.1)
    # Overhanging beveled planked lid with mitered rim frame.
    lid_y = body_h + w * .045
    lid_w = w * 1.05
    lid_h = max(.075, w * .095)
    slats = 4
    sw = (lid_w - .08) / slats
    for k in range(slats):
        lz = -lid_w * .5 + .04 + (k + .5) * sw
        box(stones, put(V((0, lid_y, lz))), (lid_w - .06, lid_h * .82, sw - .014), yaw, tint=PLANK[(k + 1) % len(PLANK)] * random.uniform(.96, 1.08), bevel=0, ao=.12)
    rim_t = max(.055, w * .07)
    for sz in (-1, 1):
        box(stones, put(V((0, lid_y + .005, sz * (lid_w * .5 - rim_t * .45)))), (lid_w, lid_h, rim_t), yaw, tint=TIMBERS[2], bevel=.012, ao=.1)
    for sx in (-1, 1):
        box(stones, put(V((sx * (lid_w * .5 - rim_t * .45), lid_y + .005, 0))), (rim_t, lid_h, lid_w), yaw, tint=TIMBERS[2], bevel=.012, ao=.1)
    # Forged dark-iron corner L-straps, lid corner clasps & crisp iron rivets.
    strap_len = max(.15, w * .22)
    strap_h = max(.045, w * .062)
    strap_t = .028
    for sy in (rail_h * .55, body_h - rail_h * .55, lid_y + .006):
        span = lid_w if sy > body_h else w * 1.01
        half = span * .5 + .004
        for sx in (-1, 1):
            for sz in (-1, 1):
                box(stones, put(V((sx * (half - strap_len * .46), sy, sz * half))), (strap_len, strap_h, strap_t), yaw, tint=IRON_BAND, bevel=0, ao=0)
                box(stones, put(V((sx * half, sy, sz * (half - strap_len * .46)))), (strap_t, strap_h, strap_len), yaw, tint=IRON_BAND, bevel=0, ao=0)
                if sy > body_h:
                    box(stones, put(V((sx * (half - strap_len * .46), sy + lid_h * .52, sz * (half - strap_len * .46)))), (strap_len * .85, .022, strap_len * .85), yaw, tint=IRON_BAND, bevel=0, ao=0)
                else:
                    box(stones, put(V((sx * (half - strap_len * .65), sy, sz * (half + .014)))), (.036, .036, .022), yaw, tint=IRON_RIVET, bevel=0, ao=0)
    block(x, y - .1, z, w, w + .1, w, yaw)
for x, z, w, yaw in ((-4.6, -1.2, 1., 12), (-5.2, 0.3, .8, 40), (4.9, -4., .9, 25), (-25.4, 11.4, .9, 10), (-19.4, 17.2, 1., 33), (-43.6, 44.6, 1., 8), (7.6, 90.6, 1., 20), (20.6, 90.4, .9, -14), (-6, 129.4, 1., 10), (-5.4, 128, .8, 44)):
    crate(x, path_at(x, z) + .02, z, w, yaw)

# The net yard: racks with nets on them, north and west of the floor.
def rack(x, z, w, tall=2.5):
    y = DECK
    for sx in (-1, 1):
        for lean in (-.5, .5):
            tube(stones, (x + sx * w / 2, y, z + lean), (x + sx * w / 2, y + tall, z), .07, .06, TIMBERS[3], n=6, bevel=0)
    tube(stones, (x - w / 2 - .3, y + tall, z), (x + w / 2 + .3, y + tall, z), .07, .07, TIMBERS[2], n=6, bevel=0)
    grid = lambda u, v: V((x + (u - .5) * w * (1 - .12 * v), y + tall - v * tall * .82 - .22 * sin(pi * u) * (1 - v * .4), z - .1 - .2 * v * sin(u * 5)))
    for u in np.linspace(0, 1, int(w / .34)):
        for a, b in zip(np.linspace(0, 1, 5), np.linspace(0, 1, 5)[1:]):
            tube(stones, grid(u, a), grid(u, b), .016, .016, ROPE * .9, n=4, bevel=0, ao=0)
    for v in np.linspace(.08, 1, 7):
        for a, b in zip(np.linspace(0, 1, 7), np.linspace(0, 1, 7)[1:]):
            tube(stones, grid(a, v), grid(b, v), .016, .016, ROPE * .9, n=4, bevel=0, ao=0)
    for u in np.linspace(.05, .95, 5):
        lump(stones, grid(u, 1) - V((0, .08, 0)), .11, random.choice((GOLD, LINEN, VIOLET)), squash=1, n=6, bevel=0, ao=0)
    block(x, y - .1, z, w + .3, tall, .6)
rack(-42.4, 46.4, 2.6); rack(-33.2, 51.4, 3.4); rack(-43.2, 42.6, 2.2)
rack(-22.4, 18., 3.2, 2.2)

# The sluice: a weir of posts and leaves from the west arm to the rock, and the cable drum on the isle.
for k in range(8):
    x, z = -13.4 - k * 2.1, 102.6 + k * 1.15
    if inside_at(x, z) > -.6:
        continue
    pile(x, z, DECK + 1.4, .3, cap=True)
    if k < 7:
        box(stones, (x - 1.05, -.6, z + .58), (2., 3., .2), degrees(math.atan2(-1.15, 2.1)) * -1, tint=random.choice(TIMBERS), bevel=.03, ao=.4)
        box(stones, (x - 1.05, DECK + .5, z + .58), (2.3, .22, .3), degrees(math.atan2(-1.15, 2.1)) * -1, tint=GOLD * .8, bevel=.02, ao=0)

# ---- boats and lilies: they go up and down with the water, which is drawn at 0 ---------------------------------------------------------------

def boat(x, z, long, yaw, cover=False, q=0):
    put, n = frame((x, .28, z), yaw), 9
    prof = lambda t: .5 * (1 - abs(2 * t - 1) ** 2.6)
    rows = [[put(V((e * long * .19 * prof(t) * 2 * s, h + .34 * abs(2 * t - 1) ** 3, (t - .5) * long))) for t in np.linspace(.01, .99, n)] for e, s, h in ((-1, 1, .32), (-1, .7, -.22), (0, 0, -.34), (1, .7, -.22), (1, 1, .32))]
    centre = put(V((0, .3, 0)))
    sheet(afloat, rows, lambda p: TIMBERS[2], lambda c: c - centre)
    sheet(afloat, rows, lambda p: PLANK[0] * .8, lambda c: centre - c)
    for t in (.3, .5, .7):
        box(afloat, put(V((0, .16, (t - .5) * long))), (long * .19 * prof(t) * 1.9, .07, .3), yaw, tint=PLANK[1], bevel=0, ao=0)
    if cover:
        # Woven ribbed boat canopy draped subtly between curved timber hoops with stitched canvas panel shading.
        s_vals = np.linspace(-1., 1., 9)
        a_vals = np.linspace(0., pi, 11)
        hoops = (-1., -1. / 3., 1. / 3., 1.)
        def canopy_pt(a, s):
            # Subtle fabric sag between arched hoops.
            d_hoop = min(abs(s - h) for h in hoops)
            sag = .042 * sin(min(1., d_hoop / (1. / 3.)) * pi * .5) * sin(a)
            return put(V((cos(a) * long * .174, .30 + sin(a) * 1.24 - sag, s * long * .205)))
        arch = [[canopy_pt(a, s) for a in a_vals] for s in s_vals]
        # Build explicit per-panel vertex colors: woven linen-ochre ribs, darker stitched seams & dusk-shaded lower eaves.
        n_s, n_a = len(s_vals), len(a_vals)
        pts_o, faces_o, cols_o = [], [], []
        for si, s in enumerate(s_vals):
            for ai, a in enumerate(a_vals):
                pts_o.append(arch[si][ai])
        for si in range(n_s - 1):
            sm = .5 * (s_vals[si] + s_vals[si + 1])
            panel_idx = int((sm + 1.) * 3.)
            for ai in range(n_a - 1):
                am = .5 * (a_vals[ai] + a_vals[ai + 1])
                # Smooth stitched canvas panels between arched hoops (subtle longitudinal weave, no checkerboard).
                base_c = (DRYREED[1].lerp(DRYREED[2], .22) if panel_idx % 2 == 0 else DRYREED[1].lerp(LINEN, .10))
                # Darker stitched seam near hoops and along lower eaves; warm sunlit crown softening along top ridge.
                d_hoop = min(abs(sm - h) for h in hoops)
                seam = .84 if d_hoop < .14 else 1.0
                crown = .82 + .24 * sin(am)
                eave = .86 if (am < .35 or am > pi - .35) else 1.0
                c_out = base_c * seam * crown * eave
                f = [si * n_a + ai, (si + 1) * n_a + ai, (si + 1) * n_a + ai + 1, si * n_a + ai + 1]
                m_pt = sum((pts_o[k] for k in f), V((0, 0, 0))) / 4
                nrm = (pts_o[f[1]] - pts_o[f[0]]).cross(pts_o[f[2]] - pts_o[f[0]])
                if nrm.dot(m_pt - centre) < 0:
                    f = f[::-1]
                faces_o.append(f)
                cols_o.append(c_out)
                faces_o.append(f[::-1])
                cols_o.append(c_out * .56)
        afloat.add(pts_o, faces_o, cols_o)
        # Curved timber arched hoop ribs + ridge pole + side eaves battens.
        for hs in hoops:
            h_pts = [canopy_pt(a, hs) + (canopy_pt(a, hs) - centre).normalized() * .018 for a in np.linspace(0., pi, 9)]
            for p0, p1 in zip(h_pts, h_pts[1:]):
                tube(afloat, p0, p1, .034, .034, TIMBERS[1], n=5, bevel=0, ao=0)
        tube(afloat, put(V((0, 1.56, -long * .215))), put(V((0, 1.56, long * .215))), .038, .038, TIMBERS[2], n=5, bevel=0, ao=0)
        for sx in (-1, 1):
            tube(afloat, put(V((sx * long * .176, .31, -long * .21))), put(V((sx * long * .176, .31, long * .21))), .032, .032, TIMBERS[2], n=5, bevel=0, ao=0)
        paper(*put(V((0, 1.5, -long * .24))), 1., q, into=afloat, trim=afloat, listed=False)
for x, z, long, yaw, cover in ((-9.6, -3.4, 5.4, 70, True), (8.8, 6.2, 3.6, 20, False), (24.4, 30, 6.4, 8, True), (-15.4, 17.4, 3.6, -24, False), (-27.6, 12, 4.4, 14, False), (34, 40, 6.8, -30, True), (-6, 20, 5.6, 62, True), (-46.4, 58, 4, 10, False),
                                (41, 104, 4.6, 30, False), (-18, 100, 5, 80, True), (20, 108, 4, -50, False), (46.4, 74, 6, 4, True), (-34, 92, 4.4, 60, False)):
    if inside_at(x, z) < -1.4 and not any(abs(x - p) < w / 2 + 2 and abs(z - q) < d / 2 + 2 for p, q, w, d in homes):
        boat(x, z, long, yaw, cover)

def lily(x, z, r):
    a0 = random.uniform(0, 6.3)
    loop = [V((x + cos(a0 + t) * r, .035, z + sin(a0 + t) * r)) for t in np.linspace(.22, 2 * pi - .22, 10)] + [V((x, .035, z))]
    c = random.choice(LEAFY).lerp(WILLOW[1], random.uniform(0, .4))
    f = list(range(11))
    if (loop[1] - loop[0]).cross(loop[2] - loop[0]).y < 0:
        f = f[::-1]
    afloat.add(loop, [f], [c])
    if random.random() < .16:
        for k in range(2):
            flower(afloat, (x + .1, .1 + .06 * k, z), r * (.6 - .2 * k), tint=random.choice((LILAC[3], lin("f3c9e6"), LINEN)), cup=.5 + .3 * k)
patches = [(random.uniform(-48, 48), random.uniform(-10, 136)) for _ in range(120)]
for px, pz in patches:
    if ground_at(px, pz) > -.8 or inside_at(px, pz) > -1.6:
        continue
    for _ in range(random.randrange(4, 13)):
        x, z, r = px + random.gauss(0, 1.3), pz + random.gauss(0, 1.1), random.uniform(.2, .5)
        if inside_at(x, z) < -r - .3 and ground_at(x, z) < -.4:
            lily(x, z, r)

# ---- what moves -------------------------------------------------------------------------------------------------------------------------------

raft = piece("Float")                                                  # 4 m square, its top at 0
for k in range(9):
    box(raft, (-1.78 + k * .445, -.05, 0), (.42, .1, 4.), tint=random.choice(PLANK) * 1.06, bevel=.02, ao=.05)
for e in (-1, 1):
    box(raft, (0, -.2, e * 1.6), (4., .2, .3), tint=TIMBERS[2], bevel=.03)
    box(raft, (e * 1.96, -.04, 0), (.16, .22, 4.1), tint=TIMBERS[3], bevel=.03)
    for f in (-1, 1):
        box(raft, (e * 1.84, .03, f * 1.84), (.5, .16, .5), tint=GOLD * .9, bevel=.04, ao=0)
    tube(raft, (e * 1.1, -.44, -1.7), (e * 1.1, -.44, 1.7), .3, .3, WALLS[1], n=10, bevel=.02)

stand = piece("Stand")                                                 # the wheel's block; the wheel's middle is 1.25 m up
box(stand, (0, .12, .1), (1.5, .24, 1.1), tint=GOLD * .7, bevel=.05)
hull(stand, [V((sx * w, h, .28 + sz * .22)) for w, h in ((.42, .2), (.2, 1.4)) for sx in (-1, 1) for sz in (-1, 1)], TIMBERS[3], bevel=.04)
tube(stand, (0, 1.25, .4), (0, 1.25, -.08), .12, .12, GOLD_LIT, n=9, bevel=.01)
turn_ = piece("Turn")
for a, b in zip(np.linspace(0, 2 * pi, 17), np.linspace(0, 2 * pi, 17)[1:]):
    tube(turn_, (cos(a) * .62, sin(a) * .62, 0), (cos(b) * .62, sin(b) * .62, 0), .065, .065, GOLD, n=6, bevel=0, ao=0)
for k in range(8):
    a = k * pi / 4
    tube(turn_, (0, 0, 0), (cos(a) * .84, sin(a) * .84, 0), .04, .045, GOLD_LIT, n=6, bevel=0, ao=0)
lump(turn_, (0, 0, -.02), .16, GOLD_LIT, squash=1, n=9, bevel=0, ao=0)

shrine = piece("Shrine")                                               # where the flame burns first: a bowl on a stone, under a little roof
for r, y0, y1, tint in ((1.25, 0, .3, STONEWORK[1]), (.9, .3, .62, STONEWORK[0]), (.42, .62, 1.02, STONEWORK[2])):
    tube(shrine, (0, y0, 0), (0, y1, 0), r, r * .95, tint, n=10, bevel=.04, ao=.25)
hull(shrine, ring_points((0, 1., 0), (0, 1.3, 0), .3, .62, 12), GOLD, bevel=.03)
for a in np.linspace(0, 2 * pi, 9)[:-1]:
    lump(shrine, (cos(a) * .62, 1.3, sin(a) * .62), .08, GOLD_LIT, squash=1, n=6, bevel=0, ao=0)

beacon = piece("Beacon")                                               # a cage as tall as two people; the flame goes into its bowl
tube(beacon, (0, 0, 0), (0, .5, 0), 1., .86, STONEWORK[1], n=10, bevel=.05, ao=.25)
tube(beacon, (0, .5, 0), (0, 1.1, 0), .34, .3, STONEWORK[0], n=9, bevel=.03)
hull(beacon, ring_points((0, 1.08, 0), (0, 1.42, 0), .34, .74, 12), GOLD, bevel=.03)
for k in range(6):
    a = k * pi / 3
    at = lambda r, y: V((cos(a) * r, y, sin(a) * r))
    for p, q in ((at(.72, 1.4), at(.86, 2.2)), (at(.86, 2.2), at(.7, 3.1)), (at(.7, 3.1), at(.12, 3.5))):
        tube(beacon, p, q, .045, .045, GOLD, n=6, bevel=0, ao=0)
hull(beacon, ring_points((0, 3.3, 0), (0, 3.7, 0), .95, .16, 12), SLATE[0], bevel=.03, ao=.1)
lump(beacon, (0, 3.8, 0), .14, GOLD_LIT, squash=1.4, n=8, bevel=0, ao=0)

fire = piece("Fire", "fire")                                           # a flame a metre high, its foot at 0; the game makes it dance
for r, h, c, lift in ((.36, 1., lin("ff9a3a"), 0), (.24, .72, lin("ffc860"), .03), (.13, .42, lin("fff2c4"), .06)):
    prof = [(0, .35), (.12, .86), (.28, 1.), (.5, .72), (.75, .34), (1., .02)]
    rows = [[V((cos(a) * r * k + .08 * r * sin(t * 5), lift + t * h, sin(a) * r * k - (.36 - r) * .9)) for a in np.linspace(0, 2 * pi, 10)] for t, k in prof]
    sheet(fire, rows, lambda p: c, lambda m: V((m.x, 0, m.z + .001)))

hand = piece("Hand")                                                   # the carried lantern hangs from 0
hull(hand, ring_points((0, -.1, 0), (0, -.22, 0), .05, .24, 8), SLATE[1], bevel=.01, ao=0)
for a in np.linspace(0, 2 * pi, 6)[:-1]:
    tube(hand, (cos(a) * .2, -.2, sin(a) * .2), (cos(a) * .2, -.72, sin(a) * .2), .02, .02, GOLD, n=5, bevel=0, ao=0)
tube(hand, (0, -.7, 0), (0, -.78, 0), .25, .25, GOLD, n=8, bevel=.01, ao=0)
tube(hand, (0, 0, 0), (0, -.12, 0), .02, .02, GOLD, n=5, bevel=0, ao=0)

great = piece("Great", "light3")                                       # the gate's lantern: 3.4 m across, 4.4 m high, hanging from 0
prof = [(.5, .7), (.8, 1.25), (1.4, 1.62), (2.3, 1.72), (3.2, 1.6), (3.8, 1.22), (4.1, .7)]
rows = [[V((cos(a) * r, -h, sin(a) * r)) for a in np.linspace(0, 2 * pi, 25)] for h, r in prof]
sheet(great, rows, lambda p: PAPER.lerp(PAPER_DEEP, clamp(abs(-p.y - 2.3) * .42)), lambda c: V((c.x, 0, c.z)))
cage = piece("GreatCage")
for h, r in ((.42, .78), (4.12, .78)):
    tube(cage, (0, -h, 0), (0, -h - .16, 0), r, r, GOLD, n=16, bevel=.02, ao=0)
for h, r in prof[1:-1]:
    for a, b in zip(np.linspace(0, 2 * pi, 25), np.linspace(0, 2 * pi, 25)[1:]):
        tube(cage, (cos(a) * (r + .02), -h, sin(a) * (r + .02)), (cos(b) * (r + .02), -h, sin(b) * (r + .02)), .035, .035, TIMBERS[1], n=4, bevel=0, ao=0)
tube(cage, (0, .4, 0), (0, -.45, 0), .07, .07, GOLD, n=7, bevel=0)
hull(cage, ring_points((0, 0, 0), (0, -.46, 0), .3, 1.15, 12), SLATE[0], bevel=.03)
for k in range(5):
    tube(cage, (0, -4.28 - k * .3, 0), (0, -4.56 - k * .3, 0), .09 + .02 * (k % 2), .06, VIOLET if k % 2 else GOLD, n=7, bevel=0, ao=0)

GATE_WIDE, GATE_TALL = 5.6, 4.6
gate = piece("Gate")                                                   # reeds of gold before dark boards; it sinks into the ground
box(gate, (0, GATE_TALL / 2, .1), (GATE_WIDE, GATE_TALL, .2), tint=TIMBERS[1], bevel=.03, ao=.3)
for e in (-1, 0, 1):
    box(gate, (e * (GATE_WIDE / 2 - .1), GATE_TALL / 2, 0), (.24, GATE_TALL, .34), tint=GOLD * .85, bevel=.03, ao=0)
for y in (.12, GATE_TALL - .12):
    box(gate, (0, y, 0), (GATE_WIDE, .24, .34), tint=GOLD * .85, bevel=.03, ao=0)
for e in (-1, 1):
    for k in range(9):
        x0, lean, tall = e * 1.4 + (k - 4) * .22, random.uniform(-.25, .5), random.uniform(2.2, 3.9)
        last = V((x0, .2, -.04))
        for t in (.35, .7, 1.):
            p = V((x0 + lean * t * t, .2 + tall * t, -.04))
            tube(gate, last, p, .035 * (1.2 - t * .6), .035 * (1.1 - t * .7), GOLD_LIT, n=5, bevel=0, ao=0)
            last = p
        if k % 2 == 0:
            hull(gate, [last + V((dx, dy, dz)) for dx, dy in ((-.09, -.1), (.09, -.1), (.12, .4), (-.02, .55)) for dz in (-.03, .03)], GOLD_LIT, bevel=0, ao=0)

def blades(module, x, y, z, n, tall, tints, wide=.05, spread_=.5, plume=0.):
    """Reeds: long bent blades from one root, some with a plume."""
    for _ in range(n):
        a, lean, h = random.uniform(0, 6.3), random.uniform(.08, .5), tall * random.uniform(.6, 1.1)
        d, s = V((cos(a), 0, sin(a))), V((-sin(a), 0, cos(a)))
        root, c = V((x, y, z)) + d * random.uniform(0, spread_), random.choice(tints) * random.uniform(.85, 1.12)
        mid, tip = root + V((0, h * .6, 0)) + d * h * lean * .28, root + V((0, h, 0)) + d * h * lean
        w = wide * random.uniform(.7, 1.2)
        points = [root - s * w, root + s * w, mid + s * w * .8, mid - s * w * .8, tip]
        f = [[0, 1, 2, 3], [3, 2, 4]]
        module.add(points * 2, f + [[j + 5 for j in k[::-1]] for k in f],   # each side has its own points, or Blender keeps only one
                   [[(c * .55 if i < 2 else c if i < 4 else c * 1.2) for i in k] for k in f] + [[(c * .55 if i < 2 else c if i < 4 else c * 1.2) for i in k[::-1]] for k in f])
        if random.random() < plume:
            lump(module, tip + V((0, .05, 0)), .13, LINEN.lerp(LILAC[1], random.uniform(0, .5)), squash=2.2, n=6, bevel=0, ao=.1)
wall_ = piece("Reeds", "leafy")                                        # dry reeds right across a boardwalk, which runs along z
for x in np.arange(-3., 3.05, .3):
    for z in (-.35, .1, .5):
        blades(wall_, x + random.uniform(-.1, .1), 0, z, 7, 2.5, DRYREED, .075, .2, .22)

leaf_ = piece("Leaf")                                                  # the footbridge's leaf along -z from its hinge, 4.8 m long
for k in range(11):
    box(leaf_, (0, -.04, -.22 - k * .435), (4.9, .1, .41), tint=random.choice(PLANK), bevel=.02, ao=.05)
for e in (-1, 1):
    box(leaf_, (e * 2.3, -.18, -2.4), (.2, .22, 4.8), tint=TIMBERS[2], bevel=.02)
    box(leaf_, (e * 2.4, .06, -2.4), (.1, .12, 4.8), tint=GOLD * .85, bevel=.02, ao=0)

post = piece("Post")                                                   # one of the four lanterns in the court; its bowl is 1.9 m up
tube(post, (0, -.3, 0), (0, .3, 0), .7, .6, STONEWORK[1], n=9, bevel=.04, ao=.3)
tube(post, (0, .3, 0), (0, 1.75, 0), .13, .11, GOLD * .7, n=8, bevel=.02)
hull(post, ring_points((0, 1.7, 0), (0, 1.92, 0), .16, .42, 10), GOLD, bevel=.02)
for k in range(4):
    a = pi / 4 + k * pi / 2
    tube(post, (cos(a) * .4, 1.9, sin(a) * .4), (cos(a) * .4, 2.75, sin(a) * .4), .035, .035, GOLD, n=5, bevel=0, ao=0)
hull(post, ring_points((0, 2.72, 0), (0, 3.05, 0), .62, .08, 8), SLATE[0], bevel=.02, ao=0)

PLACES["shrine"] = three(SHRINE[0], DECK, SHRINE[1])
PLACES["beacons"] = [{"at": three(x, DECK, z)} for x, z in BEACONS]
PLACES["wheels"] = [{"at": three(x, DECK, z)} for x, z in WHEELS]
PLACES["floats"] = [{"at": three(x, 0, z), "size": size, "yaw": yaw} for (x, z), size, yaw in FLOATS]
PLACES["reeds"] = [{"at": three(x, DECK, z), "yaw": round(90 - way, 2)} for (x, z), way in REEDS]
(bx, bz), half = BRIDGE
line = curve(FOOTWAY, .35)
k = min(range(len(line) - 1), key=lambda i: math.hypot(line[i][0] - bx, line[i][1] - bz))
hx, hz = line[k + 1][0] - line[k][0], line[k + 1][1] - line[k][1]
size = math.hypot(hx, hz)
PLACES["leaf"] = {"at": three(bx + hx / size * (half + .1), DECK, bz + hz / size * (half + .1)), "yaw": round(degrees(math.atan2(hx, hz)), 2)}
PLACES["gate"] = three(GATE[0], path_at(*GATE), GATE[1])
PLACES["great"] = three(GATE[0], DECK + 11.2, GATE[1] - .4)
PLACES["posts"] = [{"at": three(MIDDLE[0] + cos(radians(a)) * 11.6, COURT, MIDDLE[1] + sin(radians(a)) * 11.6)} for a in (40, 140, 220, 320)]
for x, z in (SHRINE, *BEACONS):
    block(x, DECK - .2, z, 1.6, 2.2, 1.6)
for x, z in WHEELS:
    block(x, DECK - .2, z + .2, 1.3, 2., .9)

# ---- the gate -----------------------------------------------------------------------------------------------------------------------------------

def arch_gate(x, y, z, half, tall, tints=STONEWORK, thick=1.5, veined=True):
    """Two piers and a round arch of cut stone, with the network's gold on it."""
    for e in (-1, 1):
        for k in range(int(tall / .7)):
            stone(stones, (x + e * (half + thick / 2), y + .35 + k * .7, z), (thick, .69, thick), rough=.04, chips=2, tint=random.choice(tints), bevel=.06)
        block(x + e * (half + thick / 2), y - .2, z, thick, tall + 2, thick)
    n = 15
    for i in range(n):
        t = pi * (i + .5) / n
        r = half + thick / 2
        stone(stones, (x + cos(t) * r, y + tall + sin(t) * r, z), (pi * r / n * 1.06, thick, thick * .94), rough=.03, chips=1, tint=random.choice(tints), roll=degrees(t) - 90, bevel=.05)
    if veined:
        line_ = [(-half - thick / 2, .4), (-half - thick * .6, tall * .5), (-half - thick * .4, tall)] + [(cos(t) * (half + thick * .54), tall + sin(t) * (half + thick * .54)) for t in np.linspace(pi * .9, pi * .1, 11)]
        for p, q in zip(line_, line_[1:]):
            a, b = V((x + p[0], y + p[1], z - thick * .54)), V((x + q[0], y + q[1], z - thick * .54))
            tube(stones, a, b, .1, .1, GOLD_LIT, n=6, bevel=0, ao=0)
            lump(stones, b, .16, GOLD_LIT, squash=1, n=7, bevel=0, ao=0)
GY = path_at(*GATE)
arch_gate(GATE[0], GY, GATE[1] + .6, 2.95, 8.2, thick=2.)
# The dam on both sides of it: courses of stone, a walk with a roof on top.
def dam():
    for side in (-1, 1):
        for k in range(8):
            x = 5.2
            while x < 20:
                wide = random.uniform(.9, 1.8)
                cx = GATE[0] + side * (x + wide / 2)
                x += wide
                y = -.2 + k * .72
                foot = ground_at(cx, GATE[1] + .8)
                if y + .36 < foot - .6 and k < 6 or inside_at(cx, GATE[1] - .6) > -.3 and y < 0:
                    continue
                stone(stones, (cx, y + .36, GATE[1] + .9), (wide * .985, .71, 1.8), rough=.04, chips=random.choice((0, 1, 2)), tint=random.choice(STONEWORK), bevel=.05, ao=.2)
        x0 = GATE[0] + side * 12.6
        for px in np.linspace(-6.4, 6.4, 6):
            tube(stones, (x0 + px, 5.4, GATE[1] + .3), (x0 + px, 7.6, GATE[1] + .3), .14, .13, TIMBERS[3], n=7, bevel=.02)
        for px in np.linspace(-5, 5, 4):
            paper(x0 + px, 7.5, GATE[1] + .1, 1.05, 3, listed=False)
        roof(stones, (x0, 7.6, GATE[1] + .8), 13.4, 2.6, 1.5, .7, .3, 5.6, steps_=5, sides=6, snow=9, tints=SLATE, eave=TIMBERS[1])
        block(x0 - side * 1., -1, GATE[1] + .9, 15.4, 8, 1.9)
dam()
roof(stones, (GATE[0], DECK + 11.9, GATE[1] + .6), 9.6, 3.4, 2.4, .9, .5, 3., steps_=7, sides=6, snow=9, tints=SLATE, eave=TIMBERS[1])
box(stones, (GATE[0], DECK + 11.7, GATE[1] + .3), (10.4, .5, 2.6), tint=TIMBERS[2], bevel=.05)
for e in (-1, 1):
    tube(stones, (GATE[0] + e * 4.2, DECK + 7.6, GATE[1] + .4), (GATE[0] + e * 4.2, DECK + 11.7, GATE[1] + .4), .3, .26, TIMBERS[3], n=8, bevel=.03)

# ---- the drowned court ---------------------------------------------------------------------------------------------------------------------------

CX, CZ = MIDDLE
WET = [lin(h) for h in ("6f6a99", "625d8c", "7b76a6", "565180", "68639a")]
ring_floor(CX, CZ, COURT, RADIUS, WET, ((4.4, .5), (10.4, .55)))
for r in (4.48, 4.82, 10.48, 10.87, 16.2):
    inlaid(CX, CZ, COURT, r)
for k in range(12):
    a = 2 * pi * k / 12
    d, s, m = V((cos(a), 0, sin(a))), V((-sin(a), 0, cos(a))), V((CX, COURT + .036, CZ))
    gold([m + d * q + s * w for q, w in ((11.1, -.18), (11.1, .18), (11.9 if k % 3 else 13., .1), (11.9 if k % 3 else 13., -.1))])
masonry(circle(CX, CZ, RADIUS), 3, parapet=.5, gap=5.2, lamps=0)

def colonnade(first, last, r, bays, top, tumbled=.3):
    """Arches standing in the water round the court; some have fallen."""
    for i in range(bays + 1):
        a = radians(first + (last - first) * i / bays)
        x, z = CX + cos(a) * r, CZ + sin(a) * r
        fallen, y = random.random() < tumbled, -.9
        n = int((top - y) / .8) if not fallen else random.randrange(2, 5)
        if hides(x, z, y + n * .8):
            continue
        for k in range(n):
            stone(stones, (x, y + .4 + k * .8, z), (1.25 + .25 * (k == 0), .79, 1.25 + .25 * (k == 0)), 90 - degrees(a), rough=.05, chips=2 if k < n - 1 else 3, tint=random.choice(STONEWORK).lerp(SLIME, clamp(.5 - k * .16)), bevel=.06, ao=.2)
        block(x, -1, z, 1.3, top, 1.3, 90 - degrees(a))
        if i < bays and not fallen and random.random() > tumbled:
            b = radians(first + (last - first) * (i + 1) / bays)
            p, q = V((x, top, z)), V((CX + cos(b) * r, top, CZ + sin(b) * r))
            half = (q - p).length / 2
            u, mid = (q - p).normalized(), (p + q) / 2
            for j in range(9):
                t = pi * (j + .5) / 9
                c = mid + u * cos(t) * half * .92 + V((0, sin(t) * half * .8 - .3, 0))
                stone(stones, c, (pi * half / 9 * 1.05, .7, 1.1), degrees(math.atan2(-u.z, u.x)), rough=.03, chips=1, tint=random.choice(STONEWORK), roll=degrees(t) - 90, bevel=.05)
            box(stones, mid + V((0, half * .8 + .25, 0)), ((q - p).length + 1.1, .5, 1.3), degrees(math.atan2(-u.z, u.x)), tint=STONEWORK[2], bevel=.05)
colonnade(18, 70, 20.6, 5, 4.6)
colonnade(110, 162, 20.6, 5, 4.6)
colonnade(172, 196, 21.4, 2, 3.4, .5); colonnade(-16, 8, 21.4, 2, 3.4, .5)
arch_gate(2, COURT, 187.2, 2.8, 3.4, thick=1.4)
# Roofs of the houses that stood here before the water came.
for x, z, w, d, lit in ((-17.6, 153.2, 5.4, 3.6, True), (21.4, 152.8, 5., 3.4, True), (27, 160, 4.4, 3.4, False), (-23.4, 160.6, 4.6, 3.4, False)):
    if hides(x, z, 2.2):
        continue
    box(stones, (x, -.5, z), (w, 1.7, d), tint=WALLS[0], bevel=.03, ao=.3)
    panes(x - w * .2, .16, z - d / 2, 1.1, .42, 3, 2)
    roof(stones, (x, .32, z), w, d, 1.7, .6, .28, (w - d) / 2, steps_=6, sides=4, snow=9, tints=SLATE, eave=TIMBERS[1])

# ---- on the cliff ------------------------------------------------------------------------------------------------------------------------------------

def crown(x, z, r):
    """A dome of glass on a ring of stone, with a light in it."""
    y = ground_at(x, z)
    tube(stones, (x, y - 1.5, z), (x, y + 2.2, z), r * 1.06, r * 1.02, STONEWORK[1], n=20, bevel=.06, ao=.2)
    rows = [[V((x + cos(a) * r * cos(e), y + 2.2 + sin(e) * r * .8, z + sin(a) * r * cos(e))) for a in np.linspace(0, 2 * pi, 21)] for e in np.linspace(0, pi / 2 - .02, 7)]
    sheet(lights[3], rows, lambda p: PAPER.lerp(lin("8fb4d8"), clamp((p.y - y - 2) / r * 1.3)), lambda c: c - V((x, y, z)))
    for a in np.linspace(0, 2 * pi, 11)[:-1]:
        for e, f in zip(np.linspace(0, pi / 2, 7), np.linspace(0, pi / 2, 7)[1:]):
            tube(stones, (x + cos(a) * (r + .05) * cos(e), y + 2.2 + sin(e) * r * .81, z + sin(a) * (r + .05) * cos(e)), (x + cos(a) * (r + .05) * cos(f), y + 2.2 + sin(f) * r * .81, z + sin(a) * (r + .05) * cos(f)), .09, .09, GOLD, n=5, bevel=0, ao=0)
crown(40, 160, 6.5)

def elder(x, z, tall, wide):
    """The great tree on the cliff."""
    y = ground_at(x, z) - 1
    line_ = [V((x, y, z)), V((x + 1.2, y + tall * .2, z)), V((x + .2, y + tall * .42, z - .8)), V((x + 1.4, y + tall * .6, z))]
    for k, (p, q) in enumerate(zip(line_, line_[1:])):
        tube(stones, p, q, tall * (.085 - .018 * k), tall * (.068 - .016 * k), BARK[k].lerp(TIMBERS[1], .4), n=10, bevel=.05)
    for k in range(12):
        a = k * 2.4
        c = line_[-1] + V((cos(a) * wide * random.uniform(.3, .95), tall * random.uniform(-.06, .24), sin(a) * wide * .45))
        tube(stones, line_[2 + k % 2], c, tall * .02, tall * .01, BARK[1], n=6, bevel=0)
        for _ in range(3):
            lump(plants, c + V((random.gauss(0, 1.6), random.gauss(0, .5), random.gauss(0, 1.4))), wide * random.uniform(.17, .28), random.choice(LEAFY) * random.uniform(.85, 1.1), squash=.5, n=13, bevel=0, ao=.45, jitter=.07)
elder(-34, 140, 24, 13); elder(58, 134, 15, 9)

def pipe(x, low, high, r=.22):
    """The network's gold, climbing the cliff's face from ledge to ledge."""
    zs = np.arange(96, 200, .5)
    hs = np.array([ground_at(x, z) for z in zs])
    y, turn, last = low, random.choice((-1, 1)), None
    while y < high:
        k = int(np.argmax(hs > y))
        if hs[k] <= y:
            break
        p = V((x, y + .3, zs[k] - .55))
        if last is not None and (p - last).length < 6:
            tube(stones, last, p, r, r, GOLD_LIT, n=7, bevel=0, ao=.1)
            lump(stones, p, r * 1.7, GOLD, squash=1, n=8, bevel=0, ao=0)
        last = p
        if random.random() < .5:
            x2 = x + turn * random.uniform(1, 2.4)
            hs2 = np.array([ground_at(x2, z) for z in zs])
            j = int(np.argmax(hs2 > y))
            q = V((x2, y + .3, zs[j] - .55))
            if (q - p).length < 5:
                tube(stones, p, q, r, r, GOLD_LIT, n=7, bevel=0, ao=.1)
                x, hs, last = x2, hs2, q
            turn = -turn
        y += random.uniform(1.3, 2.4)
for x, low, high in ((-27, 1.5, 26), (-21, 1.5, 20), (-43, 1.5, 24), (33, 1.5, 22), (47, 1.5, 24), (-15, 2, 16)):
    pipe(x, low, high)
on_cliff, tries = 0, 0
while on_cliff < 22 and tries < 20000:
    tries += 1
    x, z = random.uniform(-64, 74), random.uniform(118, 206)
    w, d, h = random.uniform(4, 7), random.uniform(3.4, 4.4), random.uniform(2.4, 3)
    hs = [ground_at(x + sx * w / 2, z + sz * d / 2) for sx in (-1, 1) for sz in (-1, 0, 1)]
    if min(hs) < 3 or max(hs) - min(hs) > 1.3 or math.hypot(x - 40, z - 160) < 12 or math.hypot(x + 34, z - 140) < 7:
        continue
    if settle_in(x, z, w, d, h, random.choice((1, 2)), max(hs) + .2, piles=False):
        on_cliff += 1
print("[land] on the cliff", on_cliff)
for x, wide in ((-24, 1.6), (26.6, 2.), (-52, 1.4)):
    zs = np.arange(100, 170, .5)
    hs = np.array([ground_at(x, z) for z in zs])
    top = 14 if hs.max() > 14 else 6.5                                 # the first step of the cliff, where it has no second
    waterfall(x, zs[int(np.argmax(hs > top))], wide, top + .4, .1, 2.2)
for a in (150, 32, 172):
    r = np.arange(20, 44, .5)
    hs = np.array([ground_at(CX + cos(radians(a)) * q, CZ + sin(radians(a)) * q) for q in r])
    k = int(np.argmax(hs > 9))
    x, z = CX + cos(radians(a)) * r[k], CZ + sin(radians(a)) * r[k]
    waterfall(x, z, 2.2, hs[k] + .3, COURT_WATER, 2.4)

# ---- plants --------------------------------------------------------------------------------------------------------------------------------------------

def willow(x, z, tall, y=None):
    """A bent trunk, a round crown, and long strands that hang to the water."""
    y, turn = ground_at(x, z) if y is None else y, random.uniform(0, 6.3)
    lean = V((cos(turn), 0, sin(turn))) * tall * .12
    line_ = [V((x, y - .5, z)), V((x, y + tall * .25, z)) + lean, V((x, y + tall * .52, z)) + lean * .4, V((x, y + tall * .7, z)) + lean * 1.3]
    for k, (p, q) in enumerate(zip(line_, line_[1:])):
        tube(stones, p, q, tall * (.075 - .016 * k), tall * (.06 - .016 * k), random.choice(BARK).lerp(TIMBERS[1], .3), n=8, bevel=0)
    top, r = line_[-1], tall * .4
    for k in range(7):
        a = k * 2 * pi / 7 + turn
        tip = top + V((cos(a) * r * .72, tall * .1, sin(a) * r * .72))
        tube(stones, line_[2], tip, tall * .022, tall * .01, BARK[0], n=5, bevel=0)
        lump(plants, tip * .8 + top * .2 + V((0, tall * .06, 0)), r * .42, WILLOW[3] * random.uniform(.85, 1.), squash=.55, n=11, bevel=0, ao=.4, jitter=.06)
    for k in range(int(26 + tall * 5)):
        a, q = random.uniform(0, 6.3), r * random.uniform(.35, 1.08)
        p = top + V((cos(a) * q, tall * (.17 - .16 * (q / r) ** 2), sin(a) * q))
        long, c, w = min(p.y - y - random.uniform(.3, 1.4), tall * random.uniform(.36, .62)), random.choice(WILLOW), random.uniform(.12, .2)
        if long < .8:
            continue
        s, out = V((cos(a * 3), 0, sin(a * 3))), V((cos(a), 0, sin(a))) * .35
        rows = [[p + out * sin(t * 2.2) - V((0, long * t, 0)) + s * w * e * (1 - .75 * t) * (.8 + .35 * sin(t * 16 + k)) for e in (-1, 0, 1)] for t in np.linspace(0, 1, 6)]
        paint = lambda m: c * (.72 + .45 * clamp((m.y - p.y + long) / long))
        n_ = s.cross(V((0, 1, 0)))
        sheet(plants, rows, paint, lambda m: n_); sheet(plants, rows, paint, lambda m: -n_)

def lilac(x, z, r, y=None):
    y = ground_at(x, z) if y is None else y
    for _ in range(int(4 + r * 3)):
        a, q = random.uniform(0, 6.3), random.uniform(0, r)
        lump(plants, (x + cos(a) * q, y + r * random.uniform(.25, .7), z + sin(a) * q), r * random.uniform(.34, .5), random.choice(LEAFY) * .85, squash=.8, n=9, bevel=0, ao=.4)
    for _ in range(int(8 + r * 9)):
        a, q = random.uniform(0, 6.3), random.uniform(0, 1) ** .5 * r * 1.05
        c, tint = V((x + cos(a) * q, y + r * (1.15 - .6 * (q / r) ** 2) + random.uniform(-.12, .1), z + sin(a) * q)), random.choice(LILAC)
        lump(plants, c, random.uniform(.16, .3), tint, squash=.85, n=8, bevel=0, ao=.3, jitter=.09)

trees, tries = [], 0
def clear(x, z, r):
    return all(math.hypot(x - p, z - q) > r for p, q in trees) and not any(abs(x - p) < w / 2 + r * .5 and abs(z - q) < d / 2 + r * .5 for p, q, w, d in homes)
for x, z, tall in ((-8.6, 1.4, 6.5), (24.6, 24.4, 6.2), (-47.4, 47.6, 7), (25.4, 91, 6.4), (-9.6, 127.6, 6.6), (13.6, 137.4, 6.2)):
    trees.append((x, z)); willow(x, z, tall, max(ground_at(x, z), -1.4))
while len(trees) < 74 and tries < 60000:
    tries += 1
    x, z = random.uniform(-86, 90), random.uniform(-14, 206)
    h, tall = ground_at(x, z), random.uniform(4.5, 8)
    if h < .5 or inside_at(x, z) > -2.4 or not clear(x, z, 4.6) or max(abs(ground_at(x + .8, z) - h), abs(ground_at(x, z + .8) - h)) > 1. or veils(x, z, 3., 2., h + tall, h + tall) > 2:
        continue
    trees.append((x, z))
    if random.random() < .42:
        willow(x, z, tall)
    else:
        lilac(x, z, random.uniform(1.4, 2.8))
bushes, tries = 0, 0
while bushes < 130 and tries < 60000:
    tries += 1
    x, z = random.uniform(-62, 66), random.uniform(-12, 204)
    h, w, r = ground_at(x, z), inside_at(x, z), random.uniform(.5, 1.2)
    if h < .2 or w > -r - .1 or w < -14 or not clear(x, z, 1.6) or hides(x, z, h + r * 1.3) or noise.noise(V((x * .1, 9, z * .1))) < -.05:
        continue
    bushes += 1
    lilac(x, z, r)
reeds, tries = 0, 0
while reeds < 620 and tries < 90000:
    tries += 1
    x, z = random.uniform(-58, 60), random.uniform(-14, 204)
    h, w = ground_at(x, z), inside_at(x, z)
    drowned = hollow_at(x, z) > 0
    if not (LOW - .3 < h < .5) or w > -.7 or noise.noise(V((x * .14, 5, z * .14))) < (-.12 if drowned else -.02):
        continue
    tall = random.uniform(1.5, 2.4) if drowned else HIGH - h + random.uniform(.9, 1.7)
    if hides(x, z, h + tall * .92) or any(abs(x - p) < q_ / 2 + .6 and abs(z - r_) < d / 2 + 1. for p, r_, q_, d in homes):
        continue
    reeds += 1
    blades(plants, x, h - .1, z, random.randrange(9, 15), tall, REED, .065, .4, .12)
print("[land] trees", len(trees), "bushes", bushes, "reeds", reeds)

# ---- what the network remembers --------------------------------------------------------------------------------------------------------------------------

def pane(c, w, h, yaw, tilt):
    put, n = frame(c, yaw, tilt, random.uniform(-12, 12)), 7
    loop = [V((cos(t) * w * random.uniform(.8, 1.1), sin(t) * h * random.uniform(.8, 1.1), 0)) for t in np.linspace(.3, 2 * pi + .3, n + 1)[:-1]]
    pts = [put(p) for p in loop + [q * .9 for q in loop]]
    for i in range(n):
        j = (i + 1) % n
        for f in ([i, j, n + j, n + i], [n + i, n + j, j, i]):
            glows.add([pts[k] for k in f], [[0, 1, 2, 3]], [PALE])
    inner_ = lambda p: lin("6a4fb8").lerp(lin("b79cf0"), clamp((p.y - c[1] + h) / (2 * h)))
    for f in (list(range(n, 2 * n)), list(range(n, 2 * n))[::-1]):
        glows.add([pts[k] for k in f], [list(range(n))], [[inner_(pts[k]) * .8 for k in f]])
for x, y, z, w, h, yaw in ((-18, 13, 190, 1.8, 1.3, 20), (22, 16, 192, 2., 1.4, -24), (-26, 9, 176, 1.4, 1., 26), (30, 10, 178, 1.4, 1., -20), (6, 22, 204, 2.4, 1.6, 8)):
    pane((x, y, z), w, h, yaw, random.uniform(-12, 12))

# ---- the country beyond -----------------------------------------------------------------------------------------------------------------------------------

def lay_far():
    xs, zs = spread((-380, -112, 9), (-112, 118, 3.5), (118, 420, 9)), spread((NORTH - 1, 256, 3.5), (256, 350, 6), (350, 660, 11))
    x, z = np.meshgrid(xs, zs)
    y = far_height(x, z)
    rim = height(np.clip(x, -99, 103).ravel(), np.full(x.size, NORTH + 1.)).reshape(x.shape)
    seam = (x > -102) & (x < 106)
    blend = smooth(NORTH + 24, NORTH + 2, z) * seam
    y = np.where((z < NORTH + 3) & seam, np.minimum(y, rim - 1.2), y * (1 - blend) + np.maximum(rim - .4, y) * blend)
    points, faces, colors = [V(p) for p in zip(x.ravel(), y.ravel(), z.ravel())], [], []
    n = len(xs)
    for k in range(len(zs) - 1):
        for i in range(n - 1):
            for q in ([k * n + i, (k + 1) * n + i, (k + 1) * n + i + 1], [k * n + i, (k + 1) * n + i + 1, k * n + i + 1]):
                a, b, c = (points[j] for j in q)
                normal, m = (b - a).cross(c - a).normalized(), (a + b + c) / 3
                rock_ = highland.CRAG[int(m.y / 5 + 3 * noise.noise(m * .02)) % 5].lerp(highland.DEEP, .2)
                top = MEADOW_DARK.lerp(lin("5b7f86"), clamp(.5 + noise.noise(m * .02)))
                if max(p.y for p in (a, b, c)) < -3.4:
                    top = lin("5a68b4")
                faces.append(q)
                colors.append(aired(rock_.lerp(top, clamp((normal.y - .6) * 5)) * (.74 + .34 * max(0, normal.dot(SUN)) + random.uniform(-.025, .025)), m.x, m.z))
    far.add(points, faces, colors)
lay_far()
masons([lin(h) for h in ("8f8bb4", "7f7ba6", "9c98c0", "746f9c")])
settle(SNOW=lin("a9a5cc"))
viaduct((66, 214), (190, 236), 34, 2, 9); viaduct((-70, 226), (-190, 250), 38, 2, 9); viaduct((190, 236), (330, 330), 34, 0, 10)
bastion(120, 20, 268, 16, 14, 26, windows=5, vein=True); bastion(106, 18, 262, 8, 8, 18, windows=2); bastion(136, 18, 264, 9, 8, 16, windows=2)
roof(distant, (120, 46, 268), 16, 14, 9, 1.6, .5, .4, steps_=5, sides=3, snow=9, tints=SLATE)

# Halls that hang upside down in the sky over the court, dripping what they are made of.
def hanging(x, y, z, bays, s):
    pale = lin("cfc9ea")
    for i in range(bays + 1):
        px = x + (i - bays / 2) * 5 * s
        box(distant, (px, y - 3.4 * s, z), (1.3 * s, 6.8 * s, 1.6 * s), tint=pale * random.uniform(.85, 1), bevel=0, ao=.1)
        hull(distant, [V((px + e * .6 * s, y - 6.8 * s, z + f * .7 * s)) for e in (-1, 1) for f in (-1, 1)] + [V((px, y - random.uniform(9, 13) * s, z))], GOLD.lerp(pale, .5), bevel=0, ao=0)
        if i < bays:
            for t in np.linspace(0, pi, 8)[1:-1]:
                box(distant, (px + 2.5 * s + cos(t) * 2. * s, y - .9 * s - 2.1 * s + sin(t) * 2. * s, z), (.95 * s, .7 * s, 1.4 * s), roll=degrees(t) - 90, tint=pale * .9, bevel=0, ao=0)
    box(distant, (x, y + .3 * s, z), ((bays * 5 + 2.4) * s, 1.8 * s, 2.2 * s), tint=pale, bevel=0, ao=0)
    for _ in range(bays * 3):
        lump(distant, (x + random.uniform(-.5, .5) * bays * 5 * s, y + 1.6 * s, z + random.uniform(-.8, .8)), random.uniform(.9, 1.7) * s, random.choice(LILAC), squash=.6, n=9, bevel=0, ao=.3)
for x, y, z, bays, s in ((-34, 56, 236, 4, 1.5), (40, 64, 246, 5, 1.6), (4, 80, 280, 3, 1.8), (-84, 74, 270, 4, 2.), (96, 84, 290, 4, 2.)):
    hanging(x, y, z, bays, s)
# The ring round the far tower.
RX, RY, RZ = -20., 92., 520.
for a, b in zip(np.linspace(-.6, 4.6, 40), np.linspace(-.6, 4.6, 40)[1:]):
    p, q = (V((RX + cos(t) * 46, RY + sin(t) * 46, RZ)) for t in (a, b))
    tube(far, p, q, 1.7, 1.7, lin("d9d2f6"), n=6, bevel=0, ao=0)
for k in range(9):
    h = random.uniform(24, 70)
    box(far, (RX + (k - 4) * 7.6, 40 + h / 2, RZ + 6), (6, h, 6), tint=lin("bdb6e6") * random.uniform(.92, 1.05), bevel=0, ao=.2)

HORIZON, LOW_, MIDDLE_, ZENITH = lin("f3b3c0"), lin("c990cc"), lin("6f69bf"), lin("2c3585")
def heaven(p):
    e = clamp((p.y + 10) / 420)
    c = HORIZON.lerp(LOW_, clamp(e * 7)).lerp(MIDDLE_, clamp((e - .08) * 4)).lerp(ZENITH, clamp((e - .24) * 2.1))
    band_ = clamp(1.8 * noise.noise(V((p.x * .004, p.y * .026, p.z * .004))) - .05)
    return c.lerp(lin("f4b8cf"), band_ * clamp(1 - e * 2.) * .8).lerp(lin("3d3f92"), clamp(1.6 * noise.noise(V((p.x * .005 + 9, p.y * .03, p.z * .005))) - .2) * .7)
dome = [[(sin(a) * cos(e) * 700, sin(e) * 700 - 30, 40 + cos(a) * cos(e) * 700) for a in np.linspace(-pi, pi, 61)] for e in np.radians([-6, 0, 2, 4, 6, 8, 11, 14, 18, 22, 27, 33, 41, 52, 66, 89])]
sheet(sky, dome, heaven, lambda c: V((0, 60, 40)) - c)
for _ in range(90):                                                    # the first stars
    a, e = random.uniform(-1.2, 1.2), random.uniform(.3, 1.2)
    c = V((sin(a) * cos(e), sin(e), cos(a) * cos(e))) * 640 + V((0, -30, 40))
    lump(glows, c, random.uniform(.5, 1.1), lin("fff3e0"), squash=1, n=5, bevel=0, ao=0)
settle(MIST=lin("9a93d6"))
for _ in range(36):
    z = random.uniform(240, 540)
    cloud(random.uniform(-1, 1) * (90 + z * .6), -2 + (z - 200) * .05 + random.uniform(-3, 4), z, 10 + (z - 150) * .06, 6, air=True)
for x, y, z, r in ((-190, 130, 480, 32), (140, 150, 500, 34), (250, 110, 460, 28), (-290, 160, 480, 30), (-40, 180, 520, 26)):
    cloud(x, y, z, r, 7, air=True)

# ---- out --------------------------------------------------------------------------------------------------------------------------------------------------

def tiles(module, size=44.):
    """The module cut into squares, so that the game only draws those in view."""
    parts, k = {}, 0
    for f in module.faces:
        n = len(f)
        cx = sum(module.verts[i].x for i in f) / n; cy = sum(module.verts[i].y for i in f) / n
        key = (round(-cx / size), round(-cy / size))
        if key not in parts:
            parts[key] = (Module(f"{module.name}_{len(parts)}", module.material), {})
        part, index = parts[key]
        ring = []
        for i in f:
            if i not in index:
                index[i] = len(part.verts); part.verts.append(module.verts[i])
            ring.append(index[i])
        part.faces.append(ring); part.colors += module.colors[k:k + n]; part.uvs += module.uvs[k:k + n]
        k += n
    return [p for p, _ in parts.values()]
for old in (ROOT / "FBX").glob("FL_*_*.fbx"):
    old.unlink()
modules = [*tiles(ground), *tiles(cliffs), *tiles(stones), *tiles(plants), *lights, far, sky, clouds, glows, lagoon, pool, falls, afloat, deck, rail, *pieces.values()]
print("[land]", len(modules), "modules, biggest", sorted(((m.tris(), m.name) for m in modules), reverse=True)[:6], "total", sum(m.tris() for m in modules), "lamps", len(PLACES["lamps"]))
objects = export(ROOT / "FBX", modules)
(ROOT / "FBX" / "places.json").write_text(json.dumps(PLACES, indent=1), encoding="utf-8")
for name in ("FL_Rail", "FL_Deck"):
    objects[name].hide_render = objects[name].hide_viewport = True
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "FenlightLand.blend"))

def put_at(name, at, yaw=0., copy=False):
    o = objects[name]
    if copy:
        o = o.copy()
        bpy.context.scene.collection.objects.link(o)
    o.location, o.rotation_euler = (-at[0], -at[2], at[1]), (0, 0, -radians(yaw))
WATER = LOW if "low" in sys.argv else HIGH
for name in ("FL_Water", "FL_Afloat"):
    put_at(name, (0, WATER, 0))
for f in PLACES["floats"]:
    put_at("FL_Float", (f["at"][0], WATER + .45, f["at"][2]), f["yaw"], True)
for w in PLACES["wheels"]:
    put_at("FL_Stand", w["at"], 0, True); put_at("FL_Turn", (w["at"][0], w["at"][1] + 1.25, w["at"][2]), 0, True)
put_at("FL_Shrine", PLACES["shrine"]); put_at("FL_Fire", (PLACES["shrine"][0], DECK + 1.2, PLACES["shrine"][2]))
for b in PLACES["beacons"]:
    put_at("FL_Beacon", b["at"], 0, True)
for r in PLACES["reeds"]:
    put_at("FL_Reeds", r["at"], r["yaw"], True)
for p in PLACES["posts"]:
    put_at("FL_Post", p["at"], 0, True); put_at("FL_Fire", (p["at"][0], 1.85, p["at"][2]), 0, True)
put_at("FL_Leaf", PLACES["leaf"]["at"], PLACES["leaf"]["yaw"]); put_at("FL_Gate", PLACES["gate"])
for name in ("FL_Great", "FL_GreatCage"):
    put_at(name, PLACES["great"])
for name in ("FL_Hand", "FL_Float", "FL_Stand", "FL_Turn", "FL_Beacon", "FL_Reeds", "FL_Post"):
    objects[name].hide_render = True

if "preview" in sys.argv:
    out = Path(sys.argv[sys.argv.index("preview") + 1])
    out.mkdir(parents=True, exist_ok=True)
    only = [a[5:].split(",") for a in sys.argv if a.startswith("only=")]
    preview(out, [m for n, m in mats.items() if n not in ("water", "unseen")], material("none", "4a9aa4"), [])
    for n in ("sky", "light0", "light1", "light2", "light3", "glow", "fire", "water"):
        mats[n].use_nodes = True
        nt = mats[n].node_tree
        if n == "water":
            nt.nodes.clear()
            glossy, end = nt.nodes.new("ShaderNodeBsdfPrincipled"), nt.nodes.new("ShaderNodeOutputMaterial")
            glossy.inputs["Base Color"].default_value, glossy.inputs["Roughness"].default_value = (*lin("2a3a8c"), 1), .12
            nt.links.new(glossy.outputs[0], end.inputs[0])
            continue
        emit = nt.nodes.new("ShaderNodeEmission")
        nt.links.new(next(k for k in nt.nodes if k.type == "VERTEX_COLOR").outputs[0], emit.inputs[0])
        nt.links.new(emit.outputs[0], next(k for k in nt.nodes if k.type == "OUTPUT_MATERIAL").inputs[0])
    bpy.data.lights["Sun"].energy, bpy.data.lights["Sun"].color = 2.4, (.86, .82, 1.)
    scene, cam = bpy.context.scene, bpy.context.scene.camera
    cam.data.clip_end = 2000
    scene.render.resolution_x, scene.render.resolution_y = 960, 540
    for name, x, y, z, pitch, back in (("01-landing", 0, 1, 1, 50, 18), ("02-first-view", 0, 3, 8, 12, 24), ("03-market", 12, 1, 30, 50, 20), ("04-broken", -14, 1, 38, 50, 18), ("05-yard", -36, 1, 44, 50, 20), ("06-boats", -22, 1, 14, 50, 18),
                                       ("07-down", -36, -1, 59, 50, 18), ("08-bed", -18, -2, 69, 50, 19), ("09-bed-east", 3, -2, 66, 50, 19), ("10-sluice", 14, 1, 94, 50, 22), ("11-floats", 34, 1, 110, 50, 22), ("12-floats-west", 20, 1, 122, 50, 20),
                                       ("13-gate", 2, 1, 131, 50, 20), ("14-gate-low", 2, 4, 134, 14, 24), ("15-court", 2, 0, 167, 46, 28), ("16-court-low", 2, 3, 164, 10, 32), ("17-whole", 0, 0, 80, 42, 170), ("18-footway", 28, 1, 62, 50, 19), ("19-town", -28, 3, 86, 22, 40)):
        if only and name[:2] not in only[0]:
            continue
        a = radians(pitch)
        cam.location = V((-x, -z, y)) + V((0, cos(a), sin(a))) * back
        cam.rotation_euler = (radians(90) - a, 0, pi)
        scene.render.filepath = str(out / f"{name}.png")
        bpy.ops.render.render(write_still=True)
