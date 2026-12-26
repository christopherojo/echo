"""The Root Hall: a round court of violet slate on the roots of felled cedars, over a hollow full of mist, toward
docs/gameplay/greenwood/02-stag.png. Read by upper.py once woodkit knows the land; not a script of its own.
"""
import numpy as np
from woodkit import *
import scenekit
from land import RING_Y
from carpentry import stack, lamp, stump, up

PLACES = {}
CX, CZ, R = COURT
Y = RING_Y
SLATE = [lin(h) for h in ("8d86a0", "7f7893", "9a93ab", "746e88", "888aa0")]
MORTAR = lin("4e4a5e")

# ---- the floor ------------------------------------------------------------------------------------------------------------------------
def disc(module, r0, r1, y, tint, n=72):
    points = [V((CX + cos(2 * pi * k / n) * q, y, CZ + sin(2 * pi * k / n) * q)) for q in (r0, r1) for k in range(n)]
    faces = [[(k + 1) % n, n + (k + 1) % n, n + k, k] for k in range(n)]
    if (points[faces[0][1]] - points[faces[0][0]]).cross(points[faces[0][2]] - points[faces[0][0]]).y < 0:
        faces = [f[::-1] for f in faces]
    module.add(points, faces, [tint] * n)
disc(court, .02, R - .1, Y + .004, MORTAR)
RINGS = ((9.6, .42), (3.4, .3))
SIZE = 1.36
for i in range(-10, 11):
    for k in range(-10, 11):
        x, z = CX + i * SIZE, CZ + k * SIZE
        if math.hypot(x - CX, z - CZ) > R + .6:
            continue
        # Square stones, cut round where the court ends; some have sunk, some are gone and moss has their place.
        poly = [(x + a * (SIZE / 2 - .03), z + b * (SIZE / 2 - .03)) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        out = []
        for a, b in poly:
            d = math.hypot(a - CX, b - CZ)
            q = min(1, (R - .32) / d) if d else 1
            out.append((CX + (a - CX) * q, CZ + (b - CZ) * q))
        big = sum(out[j][0] * out[(j + 1) % 4][1] - out[(j + 1) % 4][0] * out[j][1] for j in range(4)) / 2
        if abs(big) < .16:
            continue
        damp = noise.noise(V((x * .21, 5, z * .21)))
        tint = random.choice(SLATE) * random.uniform(.93, 1.05)
        if damp > .22:
            tint = tint.lerp(scenekit.MOSS, min(.45, (damp - .22) * 1.6))
        rise = random.uniform(.018, .034)
        hull(court, [V((a, Y + h, b)) for a, b in out for h in (rise, -.12)], tint, bevel=.025, ao=.08, jitter=.05)
for r, wide in RINGS:
    # Two rings let into it, bound in old gold.
    n = int(r * 5)
    for k in range(n):
        a, b = 2 * pi * (k + .02) / n, 2 * pi * (k + .98) / n
        hull(court, [V((CX + cos(t) * q, Y + h, CZ + sin(t) * q)) for t in (a, (a + b) / 2, b) for q in (r - wide / 2, r + wide / 2) for h in (.044, -.1)], random.choice(SLATE) * 1.16, bevel=.015, ao=.04)
    for q in (r - wide / 2 - .035, r + wide / 2 + .035):
        m = int(r * 9)
        for k in range(m):
            if noise.noise(V((cos(2 * pi * k / m) * 3, q, sin(2 * pi * k / m) * 3))) > -.34:
                a, b = 2 * pi * k / m, 2 * pi * (k + 1) / m
                points = [V((CX + cos(t) * c, Y + .05, CZ + sin(t) * c)) for c, t in ((q - .035, a), (q + .035, a), (q + .035, b), (q - .035, b))]
                court.add(points, [[0, 1, 2, 3] if (points[1] - points[0]).cross(points[2] - points[0]).y > 0 else [3, 2, 1, 0]], [BRASS_LIT * random.uniform(.8, 1.)])
for k in range(8):
    a = pi * k / 4
    d, s = V((cos(a), 0, sin(a))), V((-sin(a), 0, cos(a)))
    c = V((CX, Y, CZ))
    hull(court, [c + d * q + s * w + up(h) for q in (9.95, 11.1) for w in (-.16, .16) for h in (.05, -.1)], BRASS * .92, bevel=.015, ao=.05)
for k in range(64):
    # The rim it is held by: stones as long as an arm.
    a, b = 2 * pi * (k + .03) / 64, 2 * pi * (k + .97) / 64
    hull(court, [V((CX + cos(t) * q, Y + h, CZ + sin(t) * q)) for t in (a, b) for q in (R - .28, R + .24) for h in (.05, -.55)], random.choice(SLATE) * .92, bevel=.04, ao=.25, moss=.35)
for _ in range(240):
    # What grows between the stones.
    a, r = random.uniform(0, 2 * pi), R * random.uniform(.25, .97)
    x, z = CX + cos(a) * r, CZ + sin(a) * r
    if noise.noise(V((x * .21, 5, z * .21))) > .1:
        i, k = round((x - CX) / SIZE - .5) + .5, round((z - CZ) / SIZE - .5) + .5
        x, z = (CX + i * SIZE, z) if random.random() < .5 else (x, CZ + k * SIZE)
        tuft(plants, V((x, Y + .01, z)), random.uniform(.1, .2), random.randint(4, 7), tints=(FERN[3], FERN[2]))

# ---- what carries it -------------------------------------------------------------------------------------------------------------------
for k in range(34):
    a = 2 * pi * k / 34 + random.uniform(-.05, .05)
    d = V((cos(a), 0, sin(a)))
    top = V((CX, Y - .5, CZ)) + d * (R - .05)
    foot = V((CX, 0, CZ)) + d * (R + random.uniform(.5, 2.2))
    foot.y = min(height(foot.x, foot.z), Y - 1.2) - .3
    if k % 2:
        tube(court, foot, top, .2, .17, RAIL_WOOD[k % 3] * .9, n=8, bevel=.02, ao=.15)
    else:
        s = V((-d.z, 0, d.x)) * random.uniform(-1.2, 1.2)
        tendril(court, [top - d * .8 + up(.1), top + d * .5 + up(.05), top.lerp(foot, .4) + d * 1. + s * .5, top.lerp(foot, .8) + d * .7 + s, foot + s * 1.2 + d * .8], .42, .16, BARK_RED["wood"], n=9, moss=.35)

# ---- the two stumps that still remember ----------------------------------------------------------------------------------------------------
STUMPS = ((CX - 13.4, CZ - 10.2, 2.3, 1.7), (CX + 11.6, CZ + 13., 2.4, 1.8))
for x, z, r, tall in STUMPS:
    base = Y - 1.4
    n = 26
    for k in range(n):
        a, b = 2 * pi * k / n, 2 * pi * (k + .96) / n
        w = 1 + .1 * sin(3 * a + x)
        hull(court, [V((x + cos(t) * q * w, base + h, z + sin(t) * q * w)) for t in (a, b) for q, h in ((r * 1.35, -2.4), (r * .9, -2.4), (r, tall), (r * .82, tall))], BARK_RED["bark"] * random.uniform(.85, 1.15), bevel=.03, ao=.3, moss=.45)
    tube(court, (x, base + tall - .2, z), (x, base + tall + .01, z), r * .97, r * .97, HEART[0] * .84, n=26, bevel=0, ao=0)
    # Delicate weathered cedar heartwood memory rings inlaid in warm amber-gold (harmonised with Greenwood's cedar/moss/lantern palette).
    for q, thick, fade in ((.36, .042, 1.0), (.78, .044, .92), (1.22, .042, .84), (1.66, .038, .74)):
        if q + thick > r * .88:
            continue
        m = int(16 + q * 12)
        points = [V((x + cos(2 * pi * k / m) * c * (1 + .035 * sin(6 * pi * k / m)), base + tall + .022, z + sin(2 * pi * k / m) * c)) for c in (q, q + thick) for k in range(m)]
        faces = [[k, m + k, m + (k + 1) % m, (k + 1) % m] for k in range(m)]
        faces = [f[::-1] if (points[f[1]] - points[f[0]]).cross(points[f[2]] - points[f[0]]).y < 0 else f for f in faces]
        ringlight.add(points, faces, [lin("e6b96c") * fade] * m)
    # Soft mossy tufts hugging the outer bark rim of each ancient stump.
    for k in range(10):
        a = 2 * pi * (k + random.uniform(-.25, .25)) / 10
        mr = r * random.uniform(.82, .96)
        tuft(plants, V((x + cos(a) * mr, base + tall + .01, z + sin(a) * mr)), random.uniform(.14, .24), random.randint(5, 7), tints=(FERN[3], FERN[2]))
    for k in range(9):
        a = 2 * pi * (k + .3) / 9
        d, s = V((cos(a), 0, sin(a))), V((-sin(a), 0, cos(a))) * random.uniform(-.6, .6)
        q = V((x, base, z))
        tendril(court, [q + d * r * .9 + up(.7), q + d * (r + .7) + up(.3) + s * .4, q + d * (r + 1.7) - up(.5) + s, q + d * (r + 2.6) - up(1.8) + s * 1.6], .42, .12, BARK_RED["wood"], n=9, moss=.4)

# ---- its posts, that the stag's horns catch in --------------------------------------------------------------------------------------------------
post_, stub = piece("Post"), piece("Stub")
def timber(module, y0, y1, ragged=False):
    tube(module, (0, y0, 0), (0, y1, 0), .5, .46, LOGWOOD * 1.08, n=12, bevel=.03, ao=.12)
    if ragged:
        for k in range(9):
            a = 2 * pi * k / 9
            c = V((cos(a) * .3, y1 - .05, sin(a) * .3))
            hull(module, [c + V((cos(b) * .13, 0, sin(b) * .13)) for b in (0, 2.1, 4.2)] + [c + V((random.uniform(-.08, .08), random.uniform(.3, .85), random.uniform(-.08, .08)))], HEART[k % 3], bevel=0, ao=.05)
timber(post_, -.4, 3.5)
for y in (.35, 1.7, 3.05):
    tube(post_, (0, y - .13, 0), (0, y + .13, 0), .56, .55, BRASS, n=12, bevel=.03, ao=0)
tube(post_, (0, 3.48, 0), (0, 3.72, 0), .58, .3, BRASS, n=12, bevel=.03, ao=0)
for k in range(10):
    tube(post_, (0, 2.0 + k * .055, 0), (0, 2.06 + k * .055, 0), .54, .54, ROPE * random.uniform(.86, 1.05), n=12, bevel=.015, ao=0)
timber(stub, -.4, .62, ragged=True)
tube(stub, (0, .22, 0), (0, .48, 0), .56, .55, BRASS, n=12, bevel=.03, ao=0)
for k, a in enumerate((48, 132, 228, 312)):
    x, z = CX + cos(radians(a)) * 8.1, CZ + sin(radians(a)) * 8.1
    POINTS[f"post{k}"] = (round(x, 3), Y, round(z, 3))
    for j in range(8):
        b, c = 2 * pi * (j + .04) / 8, 2 * pi * (j + .96) / 8
        hull(court, [V((x + cos(t) * q, Y + h, z + sin(t) * q)) for t in (b, c) for q in (.5, .98) for h in (.09, -.1)], random.choice(SLATE) * .8, bevel=.03, ao=.1)

# ---- bells, lamps, what lies about ----------------------------------------------------------------------------------------------------------------
def bell(p, s=1.):
    p = V(p)
    tube(court, p - up(.18), p, .018, .018, IRON, n=5, bevel=0, ao=0)
    for r0, r1, y0, y1 in ((.05, .1, -.18, -.24), (.1, .13, -.24, -.4), (.13, .19, -.4, -.5)):
        tube(court, p + up(y1 * s), p + up(y0 * s), r1 * s, r0 * s, BRASS_LIT if r1 > .15 else BRASS, n=9, bevel=.008, ao=0)
    lump(court, p - up(.52 * s), .045 * s, IRON, squash=1, n=6, bevel=0, ao=0)
def frame_of_bells(a, wide):
    """A beam between two posts at the edge of the court, with bells on it."""
    d, s = V((cos(radians(a)), 0, sin(radians(a)))), V((-sin(radians(a)), 0, cos(radians(a))))
    c = V((CX, 0, CZ)) + d * (R + .9)
    ends = []
    for e in (-1, 1):
        q = c + s * (e * wide / 2)
        foot = V((q.x, min(height(q.x, q.z), Y) - .4, q.z))
        tube(court, foot, V((q.x, Y + 3.3, q.z)), .24, .2, RAIL_WOOD[1], n=9, bevel=.025, ao=.1)
        block(q.x, Y + 1.6, q.z, .46, 3.4, .46)
        tube(court, V((q.x, Y + 3.05, q.z)), V((q.x, Y + 3.25, q.z)), .26, .26, BRASS, n=9, bevel=.02, ao=0)
        ends.append(V((q.x, Y + 2.9, q.z)))
    girder(court, ends[0] - s * .5, ends[1] + s * .5, .2, .24, RAIL_WOOD[0], bevel=.03)
    n = int(wide / .85)
    for k in range(n):
        bell(ends[0].lerp(ends[1], (k + .7) / (n + .4)) - up(.1 + .12 * (k % 2)), random.uniform(.9, 1.35))
    for k in range(4):
        q = ends[0].lerp(ends[1], random.random())
        points = [q + s * w - up(h) for w, h in ((-.05, .1), (.05, .1), (.07, 1.), (-.03, 1.15))]
        for f in ([0, 1, 2, 3], [3, 2, 1, 0]):
            court.add(list(points), [f], [CLOTH * .95])
frame_of_bells(146, 6.4)
frame_of_bells(64, 5.2)
frame_of_bells(24, 4.4)
for a in (112, 196, 338, 300, 250):
    x, z = CX + cos(radians(a)) * (R - .5), CZ + sin(radians(a)) * (R - .5)
    lamp_post(x, Y, z, (CX - x, CZ - z))
for x, z, yaw in ((CX + 9.6, CZ - 11.4, 48), (CX - 4.4, CZ - 14.4, 8)):
    # Timbers that slid off the floor when nobody mended it any more.
    put = frame((x, Y - .1, z), yaw, roll=0)
    for k in range(4):
        girder(court, put((-1.6 + random.uniform(-.3, .3), k * .13, -.4 + k * .3)), put((1.7 + random.uniform(-.3, .3), k * .1 - .1, -.5 + k * .36)), .26, .16, random.choice(PLANK) * .85)
def shrine(x, z, y, s=1.):
    """A lantern house in the trees behind the court."""
    put = lambda a, b, c: V((x + a * s, y + b * s, z + c * s))
    box(court, put(0, .1, 0), (2.4 * s, .2 * s, 2. * s), 0, tint=PLANK[1], bevel=.03)
    for a in (-1, 1):
        for c in (-1, 1):
            girder(court, put(a * .85, .2, c * .65), put(a * .85, 1.7, c * .65), .14 * s, .14 * s, RAIL_WOOD[1])
    box(panes, put(0, .95, 0), (1.5 * s, 1.3 * s, 1.1 * s), 0, tint=GLASS, bevel=0, ao=0, jitter=0)
    for a in (-.35, 0, .35):
        girder(court, put(a, .25, -.6), put(a, 1.65, -.6), .06 * s, .06 * s, RAIL_WOOD[0])
    for h, w in ((1.7, 1.6), (2.05, 1.15), (2.4, .6)):
        hull(court, [put(a * w * q, h + t, c * w * .85 * q) for a in (-1, 1) for c in (-1, 1) for q, t in ((1, 0), (.55, .4))], lin("5d4a78") if h < 2.4 else BRASS, bevel=.03, ao=.1, moss=.3)
for x, z, y, r in ((13.6, 214.4, 17.4, 4.), (25.4, 211.4, 15.6, 3.8), (-8.4, 206.4, 18.6, 3.9)):
    platform(x, y, z, r)
shrine(13.6, 211.4, 17.6, .95), shrine(25.2, 208.4, 15.8, .95), shrine(-6.2, 203.6, 18.8, .8)
hanging((17.4, 17.6, 213.8), (21.8, 15.8, 212), .7)

# ---- the way on -----------------------------------------------------------------------------------------------------------------------------------
AX, AZ = -2.2, 220.6
ay = path_y(AX, AZ)
for s in (-1, 1):
    x = AX + s * 2.5
    tendril(court, [V((x + s * .9, ay - .5, AZ - .3)), V((x + s * .2, ay + 1.2, AZ)), V((x, ay + 2.6, AZ + .1)), V((AX + s * 1.3, ay + 3.9, AZ)), V((AX - s * .3, ay + 4.4, AZ + s * .12))], .62, .34, BARK_RED["wood"], n=12, moss=.45)
    tendril(court, [V((x + s * .3, ay - .4, AZ - .9)), V((x + s * .35, ay + 1.4, AZ - .4)), V((x - s * .1, ay + 3., AZ - .3)), V((AX + s * .6, ay + 4.5, AZ - .25))], .3, .14, BARK_RED["oak"], n=9, moss=.4)
    block(x + s * .3, ay + 1.4, AZ, .95, 3.2, .95)
    q = V((AX + s * 1.5, ay + 3.3, AZ - .5))
    lantern(q)
banner((AX, ay + 3.9, AZ - .5), (0, -1), .8, 1.5)
PLACES.update(courtMiddle=(CX, CZ), courtIn=(CX + R - 1.2, CZ - 3.7), stag=(CX - 2., CZ + 6.), onward=(AX, AZ), arch=(2.6, 210.6))

# ---- mist in the hollow ------------------------------------------------------------------------------------------------------------------------------
bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=1)
ball = bpy.context.object
BALL = [V((v.co.x, v.co.z, v.co.y)) for v in ball.data.vertices], [list(f.vertices)[::-1] for f in ball.data.polygons]
bpy.data.objects.remove(ball)
def puff(c, q):
    points = [c + V((v.x, v.y * .42, v.z)) * q * (1 + .32 * noise.noise(v * 1.5 + c) + .15 * noise.noise(v * 3.2 + c)) for v in BALL[0]]
    low, high = lin("8d78c4"), lin("d9ccf6")
    mist.add(points, BALL[1], [[low.lerp(high, max(0, min(1, (points[i].y - c.y + q * .2) / (q * .6)))) for i in f] for f in BALL[1]])
count = 0
while count < 150:
    a, r = random.uniform(0, 2 * pi), random.uniform(R + 1.5, R + 13)
    x, z = CX + cos(a) * r, CZ + sin(a) * r
    ground_, q = height(x, z), random.uniform(1., 2.5)
    if ground_ > 11.4 or stream(x, z)[0] < -1 and random.random() < .5 or road_in(x, z) > -1.6:
        count += .02
        continue
    puff(V((x, max(ground_ + .3, 9.4) + random.uniform(-.5, .9), z)), q)
    count += 1
