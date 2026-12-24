"""Claude's Greenwood behind the gate: the northern part of the same sculpted land (land.py), up to the Root Hall.

Modelled toward docs/gameplay/greenwood/01-lift.png, 02-stag.png and visuals/03 to 05: a timber settlement among giant cedars, a pond
for logs, a gorge, and a court of violet slate over a hollow full of mist.
Blender 4.2, background:  blender -b --factory-startup --python-exit-code 1 -P upper.py [-- preview FOLDER [only NAME,NAME]]

This file lays the ground, the river and what grows; carpentry.py builds what people built, roothall.py the court.
Modules with the world's origin (some cut into bands from south to north, so that only what is near is drawn):
  GU_Land     the ground                               GU_Edge    never shown: where nobody gets further
  GU_Deck     never shown: the boards as a floor       GU_Water   river and pond
  GU_Rocks, GU_Plants, GU_Rails                        GU_Works   everything the carpenters built
  GU_Hall     the hollow cedar's inside, its roots     GU_Shell   its outside, left out while somebody is in it
  GU_Court    the Root Hall's floor and what holds it  GU_Light   lanterns, windows
  GU_Rings    violet light in the court's two stumps   GU_Mist    what fills the hollow round it
  GU_Shafts, GU_Dapple as in the valley
Pieces with an origin of their own: GU_Door (a leaf of the gate, from its hinge at 0 to 1.84), GU_Bar (half of its banded bar, 0 to 2.1),
GU_Lift (platform, its top at 0), GU_Drum (the lift's wheel, turns round z), GU_Vines (what holds the wheel), GU_Raft (its top at 0,
long north to south), GU_Boom (half of the boom, 0 to 9.8), GU_Arm (a lever's), GU_Ringwood (the banded cedar as it stands, its foot
at 0; the flat it is walked on faces east), GU_Post and GU_Stub (a banded timber of the court, whole and broken).
upper.json says where everything goes.
"""
import sys, json
from pathlib import Path
ROOT = Path(__file__).resolve().parent
for folder in (ROOT, ROOT.parent):
    sys.path.insert(0, str(folder))
import numpy as np
import scenekit
from woodkit import *
import woodkit
import land
from land import LIFT, POND, BRIDGES, LODGES, lodge_size

SPLIT, NORTH = 64., 262.
random.seed(61)
bpy.ops.wm.read_factory_settings(use_empty=True)
scenekit.MOSS, scenekit.MOSS_LIT = lin("6f8038"), lin("a5b244")

class Soft(Module):
    """Ground: round where it is gentle, broken where it is steep."""
    def build(self):
        o = super().build()
        for p in o.data.polygons:
            p.use_smooth = p.normal.z > .8
        return o
class Round(Module):
    def build(self):
        o = super().build()
        o.data.polygons.foreach_set("use_smooth", [True] * len(o.data.polygons))
        return o
mats = {n: material("GD_" + n, h) for n, h in (("painted", "ffffff"), ("ground", "ffffff"), ("leafy", "ffffff"), ("water", "4e969c"), ("light", "ffd785"), ("ring", "c79bff"),
                                               ("mist", "b7a2e8"), ("shaft", "ffedae"), ("unseen", "ff00ff"))}
ground = Soft("GU_Land", mats["ground"])
rocks, rails, works, hall, shell, court = (Module("GU_" + n, mats["painted"]) for n in ("Rocks", "Rails", "Works", "Hall", "Shell", "Court"))
plants, dapple = Module("GU_Plants", mats["leafy"]), Module("GU_Dapple", mats["leafy"])
water, panes, ringlight, mist = Module("GU_Water", mats["water"]), Module("GU_Light", mats["light"]), Module("GU_Rings", mats["ring"]), Round("GU_Mist", mats["mist"])
shafts, edge_, deck = Module("GU_Shafts", mats["shaft"]), Module("GU_Edge", mats["unseen"]), Module("GU_Deck", mats["unseen"])
pieces = {}
def piece(name, stuff="painted"):
    pieces[name] = Module("GU_" + name, mats[stuff])
    return pieces[name]

# ---- the land, measured ------------------------------------------------------------------------------------------------
L = land.Land()
SKYLINE = np.minimum(land.sight(L.x, L.z, L.inside, L.path), 99)
DECKED = np.maximum(land.deck(L.x, L.z)[0], -50)
height = lambda x, z: float(L(L.ground, x, z))
road_in = lambda x, z: float(L(L.inside, x, z))
off_road = lambda x, z: max(0., -road_in(x, z))
path_y = lambda x, z: float(L(L.path, x, z))
on_deck = lambda x, z: float(L(DECKED, x, z))
stream = lambda x, z: (float(L(L.edge, x, z)), float(L(L.surface, x, z)))
hides = lambda x, z, top: top > float(L(SKYLINE, x, z)) + .35
def on_bridge(x, z, by=0.):
    return any(r[0] - by <= x <= r[1] + by and r[2] - by <= z <= r[3] + by for r, *_ in BRIDGES)
in_lodge = lambda x, z, m=0.: any(abs(x - a) < lodge_size(t)[0] + m and abs(z - b) < lodge_size(t)[1] + m for a, b, t, _ in LODGES)
in_lift = lambda x, z, m=0.: LIFT[0] - m < x < LIFT[1] + m and LIFT[2] - m < z < LIFT[3] + m
HALL, COURT = V((3.1, 0, 74.)), land.COURT
from_court = lambda x, z: math.hypot(x - COURT[0], z - COURT[1])

# Great cedars by the road, x, z and scale. The two the boards hang from stand north of them.
CEDARS = {(-13, 133.7): 1.15, (8.6, 141.4): 1.1, (12.6, 88): .9, (-28, 78): 1., (-2.5, 94.5): 1.05, (-31.4, 92): 1., (1.8, 104): .95, (-24.6, 129.6): 1., (9.8, 157.5): 1., (71.4, 164.8): 1.,
          (67.8, 187.4): 1., (54, 205.4): 1.05, (65.4, 200): 1., (13.6, 214.4): 1.2, (25.4, 211.4): 1.1, (-6.4, 190): 1.1, (-8.4, 206.4): 1.15, (8, 222): 1., (-11.6, 219.4): 1.05,
          (74, 145.4): 1., (-28.6, 118.5): .95, (-3.6, 143): 1., (42.4, 205): .95}
for (x, z), s in CEDARS.items():
    assert road_in(x, z) < -2.2 * s and stream(x, z)[0] > 1.8 and not in_lodge(x, z, 1.4), f"cedar at {x}, {z}: road {road_in(x, z):.1f}, river {stream(x, z)[0]:.1f}, lodge {in_lodge(x, z, 1.4)}"
WALKED = L.inside > .5
def in_front(x, z, wide=2.3, far=17.):
    """How much of the way a trunk here would stand in front of, in square metres."""
    i, k = int((x - L.X[0]) / L.STEP), int((z - L.Z[0]) / L.STEP)
    w = int(wide / L.STEP)
    return WALKED[k:k + int(far / L.STEP), max(0, i - w):i + w].sum() * L.STEP ** 2
FOREST, tries = [], 0
while len(FOREST) < 105 and tries < 9000:
    tries += 1
    x, z = random.uniform(-48, 86), random.uniform(SPLIT, 258)
    if off_road(x, z) > 7. and stream(x, z)[0] > 3.4 and not in_lodge(x, z, 3.5) and math.hypot(x - HALL.x, z - HALL.z) > 14 and from_court(x, z) > 21 and not in_lift(x, z, 5) \
            and in_front(x, z) < 3 and all(math.hypot(x - a, z - b) > 7. for a, b in list(CEDARS) + FOREST):
        FOREST.append((round(x, 1), round(z, 1)))
off_cedar = lambda x, z: min(math.hypot(x - a, z - b) for a, b in list(CEDARS) + FOREST)
POINTS = {}   # places in the air or on boards, for Unity
def settle():
    woodkit.settle(works=works, panes=panes, rails=rails, rocks=rocks, plants=plants, water=water, hall=hall, shell=shell, court=court, deck=deck, ringlight=ringlight, mist=mist,
                   height=height, path_y=path_y, road_in=road_in, stream=stream, off_road=off_road, off_cedar=off_cedar, in_lodge=in_lodge, on_bridge=on_bridge, hides=hides, L=L,
                   in_lift=in_lift, on_deck=on_deck, from_court=from_court, piece=piece, POINTS=POINTS, HALL=HALL, COURT=COURT, CEDARS=CEDARS,
                   mine=lambda x, z: z >= SPLIT and math.hypot(x - HALL.x, z - HALL.z) > 10.5 and not in_lift(x, z, .8) and on_deck(x, z) < -.4)
settle()
FLOW = []
for x, z, half, y in land.curve(land.COURSE, .35):
    FLOW.append((x, z, half, y, FLOW[-1][4] + math.hypot(x - FLOW[-1][0], z - FLOW[-1][1]) if FLOW else 0.))

# ---- ground, and where it ends -------------------------------------------------------------------------------------------
VIOLET = (.80, .74, 1.28)
def mood(c, x, z):
    """Toward the Root Hall everything turns violet."""
    return c.lerp(V(a * b for a, b in zip(c, VIOLET)) * 1.02, .85 * smooth(34, 17, from_court(x, z)))
lay_ground(ground, land.spread((-50, -34, 2), (-34, -28, 1), (-28, 72, .5), (72, 86, 2)), land.spread((SPLIT - .4, 232, .5), (232, NORTH - .5, 2)), mood)
EDGE = [c for c in outline() if len(c) > 12]
at_pond = lambda x, z: 30.6 < x < 53.8 and 148.4 < z < 159.8
wall_here = lambda x, z: z >= SPLIT and not in_lift(x, z, .5) and not at_pond(x, z)
raise_edge(edge_, EDGE, wall_here)
# Between the two landings the rafts are the way: closed off up and down the river.
for line in (((30.4, 149.3), (33, 147.5), (51, 147.5), (53.8, 148.)), ((30.4, 158.8), (33, 160.8), (51.5, 160.8), (54, 160.2))):
    for a, b in zip(line, line[1:]):
        for face in ([0, 1, 3, 2], [2, 3, 1, 0]):
            edge_.add([V((p[0], h, p[1])) for p in (a, b) for h in (4., 11.)], [face], [WHITE])

COURTS = (land.YARD, land.WEST, land.EAST, land.RINGWOOD)
court_in = lambda x, z: max(float(land.in_polygon(np.array([x]), np.array([z]), c)[0]) for c in COURTS)
on_ropes = lambda x, z: -8.9 < x < 2.9 and 125 < z < 133.4
inside_tree = lambda x, z: math.hypot(x - HALL.x, z - HALL.z) < 9.5
def fenced(x, z):
    if on_deck(x, z) > -.7:
        return not on_ropes(x, z)
    if from_court(x, z) < COURT[2] + .7:
        return noise.noise(V((x * .23, 1, z * .23))) > -.12       # the Root Hall's rail has fallen in places
    return court_in(x, z) > -.6
SPOTS = along_edge(EDGE, fenced, lambda x, z: wall_here(x, z) and not inside_tree(x, z))
SPOTS = [s for s in SPOTS if on_deck(s[0], s[1]) < -.5 and from_court(s[0], s[1]) > COURT[2] + .7]
brink(SPOTS)

# ---- water ----------------------------------------------------------------------------------------------------------------
def river(first, last_):
    line = []
    for i, (x, z, half, y, length) in enumerate(FLOW):
        if first >= z > last_:
            a, b = FLOW[max(0, i - 1)], FLOW[min(len(FLOW) - 1, i + 1)]
            d = V((b[0] - a[0], 0, b[1] - a[1])).normalized()
            line.append((V((x, y, z)), V((d.z, 0, -d.x)) * (half + .3), length))
    drop = lambda p: smooth(137.6, 138.8, p.z) * (1 - smooth(140.6, 141.8, p.z))
    boil = lambda p: smooth(133.6, 136.8, p.z) * (1 - smooth(138.2, 139.4, p.z))
    ribbon(line, 10, lambda p, u, _: max(.3, .62 * smooth(.62, 1, abs(u)), .86 * drop(p), .9 * boil(p), .55 * smooth(162, 176, p.z)), lambda p: .4 + .6 * max(drop(p), boil(p), .5 * smooth(160, 170, p.z)))
river(NORTH, 163.6)
river(143.2, SPLIT + .8)
px, pz, half, deep, level = POND
def pond():
    n, rings, points, faces, colors = 48, 10, [], [], []
    for r in range(rings + 1):
        for k in range(n):
            a, q = 2 * pi * k / n, r / rings * 1.06
            points.append(V((px + cos(a) * half * q, level, pz + sin(a) * deep * q)))
    foam = lambda p: V((max(.3, .62 * smooth(1.6, .2, -stream(p.x, p.z)[0])), .3, 0))
    for r in range(rings):
        for k in range(n):
            f = [r * n + k, (r + 1) * n + k, (r + 1) * n + (k + 1) % n, r * n + (k + 1) % n]
            if r == 0:
                f = f[:3]
            if (points[f[1]] - points[f[0]]).cross(points[f[2]] - points[f[0]]).y < 0:
                f = f[::-1]
            faces.append(f)
            colors.append([foam(points[i]) for i in f])
    water.add(points, faces, colors, [(p.x, -p.z) for p in points])
pond()
for _ in range(70):
    a, r = random.uniform(0, 2 * pi), random.uniform(0, 1) ** .6
    lump(rocks, (42.8 + cos(a) * r * 3.4, 3.72 + random.uniform(-.05, .45) * (1 - r), 137.4 + sin(a) * r * 1.4), random.uniform(.14, .4), FOAM, squash=.7, n=6, bevel=0, ao=.1, jitter=.03)
for s in range(0, len(FLOW) - 1, 2):
    # Along both banks, and some standing in the river.
    x, z, h, y, _ = FLOW[s]
    if not SPLIT < z < 236 or 141 < z < 166:
        continue
    d = V((FLOW[s + 1][0] - x, 0, FLOW[s + 1][1] - z)).normalized()
    side = V((-d.z, 0, d.x))
    for w in (-1, 1):
        for _ in range(2):
            q = V((x, 0, z)) + side * w * (h + random.uniform(-.6, 1.3)) + d * random.uniform(-.8, .8)
            boulder(q.x, q.z, random.choice((.45, .6, .8, 1.05, 1.3)))
    if random.random() < .34 and not 135 < z < 143:
        q, r = V((x, 0, z)) + side * random.uniform(-.7, .7) * h, random.uniform(.5, 1.1)
        if clear(q.x, q.z, r):
            taken.append((q.x, q.z, r))
            lump(rocks, (q.x, y + r * .12, q.z), r, random.choice(STONES), squash=.8, n=12, bevel=.05, ao=.4, moss=.5)
            if random.random() < .5:
                cushion((q.x, y + r * .72, q.z), r * .6)
beds(-34, 74, 66, 234)
for _ in range(1500):
    x, z = random.uniform(-40, 80), random.uniform(SPLIT, 236)
    d = off_road(x, z)
    if d > .7 and off_cedar(x, z) > 2.6 and stream(x, z)[0] > .3 and random.random() < .5 - d * .014:
        boulder(x, z, random.uniform(.25, .7) * (1 + smooth(6, 16, d) * 1.4))

# ---- what people built ---------------------------------------------------------------------------------------------------------
settle()
import carpentry, roothall
PLACES, PIECES = {**carpentry.PLACES, **roothall.PLACES}, carpentry.PIECES

# ---- what grows -----------------------------------------------------------------------------------------------------------------
WOOD = (-40, 80, SPLIT, 236)
grow(WOOD, 1.2)
hedge(SPOTS)
litter(WOOD, 1.5)
feet(CEDARS)
PALE = [lin(h) for h in ("b392ea", "cdb2f8", "9b78dc")]
for _ in range(620):
    # The Root Hall's violet flowers.
    x, z, size = COURT[0] + random.gauss(0, 14), COURT[1] + random.gauss(0, 14), random.uniform(.5, 1.)
    if not 0 > road_in(x, z) > -7 or height(x, z) < 11 or not green(x, z, .3, .5):
        continue
    at = V((x, height(x, z) - .03, z))
    tuft(plants, at, size * .5, 6, tints=(FERN[3], FERN[1]))
    for _ in range(random.randint(3, 7)):
        a, r = random.uniform(0, 2 * pi), random.uniform(0, size * .5)
        top = at + V((cos(a) * r, random.uniform(.25, .7) * size + .1, sin(a) * r))
        tube(plants, (at.x + cos(a) * r * .5, at.y, at.z + sin(a) * r * .5), top, .012, .01, FERN[1], n=4, bevel=0, ao=0)
        flower(plants, top, random.uniform(.09, .17), up=V((random.uniform(-.4, .4), 1, -.5)).normalized(), tint=random.choice(PALE), both=True)
ivied()

# ---- set into the road ------------------------------------------------------------------------------------------------------------
flat_stones(WOOD, lambda x, z: from_court(x, z) > COURT[2] + .6 and not inside_tree(x, z) and on_deck(x, z) < -.2, 520)
log_steps(land.LINES[5:])
for (cx, cz), bearing, long in (((-28, 78), 40, 6.), ((-2.5, 94.5), 130, 5.4), ((-2.5, 94.5), 175, 5.), ((-31.4, 92), 350, 5.2), ((71.4, 164.8), 170, 5.4), ((67.8, 187.4), 190, 5.6),
                                 ((1.8, 104), 150, 6.), ((9.8, 157.5), 340, 5.), ((-8.4, 206.4), 30, 6.), ((8, 222), 200, 6.)):
    a, path = radians(bearing), []
    for k in range(9):
        a += random.uniform(-.2, .2)
        r = 1.9 + long * k / 8
        q = (cx + cos(a) * r, cz + sin(a) * r)
        path.append((q[0], height(*q) + (0 if road_in(*q) > -.4 else .1) - (.25 if k == 8 else 0), q[1]))
    tendril(works, path, .3, .05, BARK_RED["wood"], n=8, moss=.45, flat=.55)

# ---- broken light ------------------------------------------------------------------------------------------------------------------
for _ in range(6200):
    x, z = random.uniform(-40, 80), random.uniform(SPLIT - 12, 232)
    if off_road(x - 6, z + 9) > 9 or rough(x, z, .13, 11) > .16:
        continue
    # The sun comes from the south-east: what lies in this shadow is further north-west, and as high as the way is there.
    y = min(path_y(x - 6, z + 9), 24) + random.uniform(15, 17)
    wide, twig = random.uniform(.35, .95), random.uniform(0, 2 * pi)
    for _ in range(random.randint(5, 10)):
        a, r = random.uniform(0, 2 * pi), wide * random.random() ** .6
        c = V((x + cos(twig) * cos(a) * r * 1.5 - sin(twig) * sin(a) * r * .8, y + random.uniform(-.1, .1), z + sin(twig) * cos(a) * r * 1.5 + cos(twig) * sin(a) * r * .8))
        turn, long = random.uniform(0, 2 * pi), random.uniform(.16, .36)
        u, w = V((cos(turn), 0, sin(turn))) * long, V((-sin(turn), 0, cos(turn))) * long * random.uniform(.45, .65)
        dapple.add([c - u, c - u * .3 + w, c + u * .45 + w * .8, c + u, c + u * .45 - w * .8, c - u * .3 - w], [list(range(6))], [FERN[0]])
SUN, LOOK = V((-.369, -.766, .527)), V((0, .485, -.875))
for x, z, wide in ((-27, 84, 2.2), (-8, 93, 1.8), (-27, 112, 1.8), (-3, 116, 2.2), (-21, 131, 2.4), (2, 138, 2.), (16, 146, 1.6), (12, 152, 2.2), (31, 164, 2.), (58, 166, 1.8), (69, 170, 2.2), (72, 181, 2.4), (63, 193, 1.8),
                   (48, 203, 2.2), (28, 201, 2.), (3, 209, 2.4), (-3, 197, 2.), (-9, 214, 2.2)):
    foot = V((x, height(x, z) - .4, z))
    top = foot - SUN * (17 / .766)
    side = SUN.cross(LOOK).normalized()
    for k, share in enumerate((1, .62, .3)):
        w, lift = side * wide * share, LOOK * .05 * k
        points, face = [foot - w * 1.25 + lift, foot + w * 1.25 + lift, top + w * .8 + lift, top - w * .8 + lift], [0, 1, 2, 3]
        if (points[1] - points[0]).cross(points[2] - points[0]).dot(LOOK) < 0:
            face = face[::-1]
        shafts.add(points, [face], [FERN[0]])

# ---- export ------------------------------------------------------------------------------------------------------------------------
modules = [ground, edge_, deck, water, *banded(rocks, (98, 136, 172)), *banded(plants, (98, 136, 172)), rails, *banded(works, (124, 172)), hall, shell, court, panes, ringlight, mist, shafts, dapple]
objects = export(ROOT / "FBX", modules + list(pieces.values()))
up = sum(p.area * (1 if p.normal.z > 0 else -1) for p in objects["GU_Land"].data.polygons)
assert up > 20000, f"ground faces up: {up}"
print("UPPER", {m.name: m.tris() for m in modules}, {m.name: m.tris() for m in pieces.values()}, "digest", digest(modules), "rails", len(posts), "rocks", len(taken), "forest", len(FOREST))
trees = []
for x, z in list(CEDARS) + FOREST:
    near = (x, z) in CEDARS
    scale = CEDARS[x, z] if near else round(random.uniform(.85, 1.2), 2)
    if near or not flown(x, z, scale):   # those by the road fade when they are in the way
        trees.append(dict(x=x, y=round(height(x, z) - .25, 2), z=z, yaw=round(degrees(x * 1.7 + z) % 360, 1), scale=scale, near=near, crown=bool(crown_shows(x, z, scale))))
on = lambda x, z: dict(x=x, y=round(path_y(x, z), 3), z=z)
spots = [dict(name=k, at=on(*p)) for k, p in PLACES.items()] + [dict(name=k, at=dict(x=p[0], y=p[1], z=p[2])) for k, p in POINTS.items()]
standing = [dict(module="GW_Lodge", x=x, y=y, z=z, yaw=yaw, scale=1.) for x, z, yaw, y in LODGES[6:]] + PIECES
(ROOT / "upper.json").write_text(json.dumps(dict(modules=[m.name for m in modules], singles=[m.name for m in pieces.values()], pieces=standing, trees=trees, solids=SOLIDS, spots=spots), indent=1), encoding="utf-8")
if "preview" in sys.argv or "blend" in sys.argv:
    exec(compile((ROOT / "look.py").read_text(encoding="utf-8"), "look.py", "exec"))
