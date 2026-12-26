"""The market's single pieces: stalls, cart, table, baskets, barrels, flowerpot, boat, winch, gull. Origin on the ground, front to -z."""
from parts import *

# ---- what is sold and what it is carried in ---------------------------------------------------------------------------
def fish(spot, at, yaw, size=.42, lean=0.):
    """Lying on its side, blue-backed."""
    turn = Matrix.Rotation(radians(yaw), 3, "Y") @ Matrix.Rotation(radians(lean), 3, "X")
    put = lambda p: V(at) + turn @ (V(p) * size)
    loop = lambda z, w, h: [put((cos(a) * w, sin(a) * h + .03, z)) for a in [2 * pi * k / 7 for k in range(7)]]
    spot.hull(loop(-.48, .03, .02) + loop(-.28, .10, .055) + loop(.0, .145, .075) + loop(.26, .08, .05) + loop(.40, .03, .025), SILVER * random.uniform(.92, 1.08), bevel=0, ao=.2, jitter=.05)
    spot.hull([put(p) for p in ((.02, .075, -.40), (.13, .070, -.05), (.05, .070, .30), (.05, .105, -.05), (.115, .02, -.1), (.02, .085, .0))], BACK * random.uniform(.9, 1.1), bevel=0, ao=0)
    spot.hull([put(p) for p in ((-.01, .02, .36), (.01, .035, .36), (.12, .02, .56), (.10, .035, .55), (-.10, .02, .55), (-.12, .035, .54), (0, .03, .47))], BACK * 1.15, bevel=0, ao=0)

def crate(spot, at, size, turn=0., slats=2):
    """An open box of boards; size is the outside."""
    w, h, d = size
    q = frame(at, turn)
    board = lambda p, s, k=1.: spot.box(q(p), s, random.choice(TIMBER) * random.uniform(.94, 1.12) * k, turn, bevel=.01, ao=.1)
    for z in (-d / 2, d / 2):
        for k in range(slats):
            board((0, h * (k + .5) / slats, z), (w, h / slats * .93, .05))
    for x in (-w / 2, w / 2):
        for k in range(slats):
            board((x, h * (k + .5) / slats, 0), (.05, h / slats * .93, d))
        for z in (-d / 2, d / 2):
            board((x, h / 2, z), (.09, h * 1.04, .09), .9)
    board((0, .04, 0), (w * .96, .06, d * .96), .9)

def basket(spot, at, r, tall, fill=None, flare=1.18):
    """Coils of wicker, light and dark in turn."""
    x, y, z = at
    n = max(4, round(tall / .075))
    for k in range(n):
        q = r * (1 + (flare - 1) * k / n)
        spot.tube((x, y + tall * k / n, z), (x, y + tall * (k + 1.02) / n, z), q * (1.03 if k % 2 else 1), q * (1.05 if k % 2 else 1.02), WICKER[k % 2] * random.uniform(.94, 1.06), n=12, bevel=0, ao=.05)
    q = r * flare
    for k in range(12):
        a, b = 2 * pi * k / 12, 2 * pi * (k + 1.06) / 12
        spot.tube((x + cos(a) * q, y + tall, z + sin(a) * q), (x + cos(b) * q, y + tall, z + sin(b) * q), .035, .035, WICKER[0] * 1.1, n=5, bevel=0, ao=0)
    if fill == "salt":
        spot.hull(ring_points((x, y + tall * .9, z), (x, y + tall + r * .28, z), q * .93, q * .55, 11) + [V((x + .02, y + tall + r * .52, z))], SALT, bevel=0, ao=.12, jitter=.03)
    elif fill == "fish":
        spot.tube((x, y + tall * .7, z), (x, y + tall * .82, z), q * .92, q * .92, DARK, n=12, bevel=0, ao=0)
        for k in range(5):
            fish(spot, (x + random.uniform(-.3, .3) * r, y + tall * .88 + .03 * k, z + random.uniform(-.3, .3) * r), random.uniform(0, 360), r * 1.35, random.uniform(-14, 14))

def barrel(spot, at, r=.34, tall=.92, fill=None):
    x, y, z = at
    for a, b, ra, rb in ((0, .28, .84, .99), (.28, .72, .99, .99), (.72, 1, .99, .84)):
        spot.tube((x, y + tall * a, z), (x, y + tall * b, z), r * ra, r * rb, random.choice(TIMBER) * 1.08, n=12, bevel=0, ao=.08)
    for t, q in ((.12, .945), (.34, 1.02), (.66, 1.02), (.88, .945)):
        spot.tube((x, y + tall * t - .025, z), (x, y + tall * t + .025, z), r * q, r * q, BRASS * .82, n=12, bevel=.004, ao=0)
    spot.tube((x, y + tall - .05, z), (x, y + tall + .004, z), r * .78, r * .78, lin("7fb2c6") if fill == "water" else TIMBER[2] * 1.1, n=12, bevel=0, ao=0)

def net(spot, a, b, c, d, cols=9, rows=7, sag=.25):
    """Cords hung between a-b along the top and d-c along the foot."""
    a, b, c, d = (V(p) for p in (a, b, c, d))
    at = lambda i, j: a.lerp(b, i / cols).lerp(d.lerp(c, i / cols), j / rows) - V((0, sag * 4 * (i / cols) * (1 - i / cols) * (1 - j / rows * .4), 0)) + V((.03 * sin(i * 2.1 + j), 0, .03 * cos(i + j * 1.7)))
    for i in range(cols):
        for j in range(rows):
            if j == 0:
                spot.tube(at(i, j), at(i + 1, j), .018, .018, ROPE, n=4, bevel=0, ao=0)
            for p, q in (((i, j), (i + 1, j + 1)), ((i + 1, j), (i, j + 1))):
                spot.tube(at(*p), at(*q), .009, .009, ROPE * .95, n=3, bevel=0, ao=0)

# ---- stalls -------------------------------------------------------------------------------------------------------------
def awning(spot, wide, stripes, high, low, back, front, tint, hem=.30, sag=.10):
    """Striped cloth from the wall down to the front poles, with a scalloped edge."""
    cols, rows = stripes * 2, 6
    at = lambda i, j: V((-wide / 2 + wide * i / cols, high + (low - high) * (j / rows) - sag * sin(pi * j / rows) - .05 * abs(sin(pi * 2 * i / cols)) * (j / rows), back + (front - back) * j / rows))
    grid = [[at(i, j) for i in range(cols + 1)] for j in range(rows + 1)]
    grid.append([at(i, rows) - V((0, hem * (1 if i % 2 else .62), 0)) for i in range(cols + 1)])
    points, faces, colors, m = [], [], [], cols + 1
    for under in (0, 1):
        base = len(points)
        points += [spot.put(p + (V((0, -.03, 0)) if r <= rows else V((0, 0, .03))) * under) for r, row in enumerate(grid) for p in row]
        for j in range(rows + 1):
            for i in range(cols):
                # From the wall the rows run down toward the viewer, so this is clockwise from above and in front.
                q = [base + j * m + i, base + j * m + i + 1, base + (j + 1) * m + i + 1, base + (j + 1) * m + i]
                faces.append(q[::-1] if under else q)
                colors.append((tint if (i // 2) % 2 == 0 else SAIL) * ((1 - .10 * j / rows if j < rows else .86) * (.62 if under else 1) * (1.03 if i % 2 else .97)))
    spot.m.add(points, faces, colors)

def stall(module, tint, wide=3.8):
    s, half = Spot(module), wide / 2
    for x in (-half, half):
        # High enough that the camera, looking down from the south, sees who stands behind the counter.
        s.pole((x, 0, -.80), (x + .02, 2.96, -.86), .075)
        s.pole((x, 0, 1.15), (x, 3.52, 1.18), .075)
        s.pole((x, 2.84, -1.0), (x, 3.42, 1.3), .055)
        s.tie((x, 2.81, -.86), (0, 1, 0), .105)
        s.tie((x, 3.34, 1.18), (0, 1, 0), .105)
        s.pole((x, 1.95, -.80), (x + (.62 if x < 0 else -.62), 2.80, -.86), .045)
    s.pole((-half - .3, 2.80, -.90), (half + .3, 2.84, -.90), .06)
    s.pole((-half - .2, 3.36, 1.22), (half + .2, 3.40, 1.22), .06)
    awning(s, wide + .5, 9, 3.56, 2.96, 1.4, -1.35, tint)
    s.box((0, .36, -.80), (wide - .3, .22, .05), TIMBER[0], bevel=.012)
    return s

def fish_stall(module):
    s = stall(module, NAVY)
    for x in (-1.18, 0, 1.18):
        # Three tilted trays of fish on ice.
        for lx in (-.46, .46):
            s.box((x + lx, .31, -.72), (.09, .62, .09), TIMBER[1], bevel=.01)
            s.box((x + lx, .37, .02), (.09, .74, .09), TIMBER[1], bevel=.01)
        tray = lambda px, py, pz: V((x + px, .63 + py + (pz + .36) * .18, pz - .36))
        s.hull([tray(px, py, pz) for px in (-.55, .55) for py in (0, .05) for pz in (-.42, .42)], TIMBER[1], bevel=.01, ao=0)
        for px in (-.56, .56):
            s.hull([tray(px + dx, py, pz) for dx in (-.03, .03) for py in (0, .24) for pz in (-.45, .45)], random.choice(TIMBER) * 1.08, bevel=.012, ao=0)
        for pz in (-.45, .45):
            s.hull([tray(px, py, pz + dz) for dz in (-.03, .03) for py in (0, .24) for px in (-.58, .58)], random.choice(TIMBER) * 1.12, bevel=.012, ao=0)
        for _ in range(16):
            s.lump(tray(random.uniform(-.44, .44), .11, random.uniform(-.34, .34)), random.uniform(.09, .15), ICE * random.uniform(.94, 1.06), n=5, squash=.7, bevel=0, ao=0)
        for f in range(6):
            fish(s, tray(-.40 + .16 * f + random.uniform(-.03, .03), .19, random.uniform(-.06, .06)), 180 + random.uniform(-12, 12), random.uniform(.52, .64), -14)
    s.box((-1.45, .40, .95), (.7, .8, .5), TIMBER[2], bevel=.02)
    basket(s, (1.35, 0, .85), .27, .36, "fish")
    # The sign, turned to whoever comes from the south.
    s.box((-2.02, 2.36, -1.12), (.07, .46, .78), TIMBER[2], bevel=.02, ao=0)
    for z in (-1.4, -.86):
        s.pole((-2.02, 2.58, z), (-2.02, 2.86, z), .012, ROPE)
    s.hull([V((-2.065, 2.36 + dy, -1.12 + dz)) for dy, dz in ((0, -.27), (.09, -.12), (.09, .05), (.02, .19), (-.09, -.12), (-.08, .05), (-.02, .19))] + [V((-2.085, 2.36, -1.1))], SAIL, bevel=0, ao=0)
    s.hull([V((x, 2.36 + dy, -1.12 + dz)) for x in (-2.06, -2.08) for dy, dz in ((0, .16), (.10, .30), (-.10, .30))], SAIL, bevel=0, ao=0)
    net(s, (-1.98, 2.95, .20), (-1.98, 3.15, 1.12), (-2.06, .75, 1.0), (-2.04, .95, .25), cols=6, rows=9)
    for z, y in ((.32, 1.35), (.55, 1.05), (.92, 1.25)):
        s.tube((-2.08, y + .55, z), (-2.08, y + .1, z), .012, .012, ROPE, n=4, bevel=0, ao=0)
        s.lump((-2.08, y, z), .115, SAIL if z < .6 else lin("6fa7a0"), squash=1.15, n=10, bevel=0, ao=.1)

def salt_stall(module):
    s = stall(module, lin("d9795a"))
    for k, x in enumerate((-1.2, 0, 1.2)):
        crate(s, (x, .5, -.40), (1.08, .34, .80))
        if k == 1:
            for _ in range(26):
                s.lump((x + random.uniform(-.4, .4), .82 + random.uniform(0, .08), -.40 + random.uniform(-.28, .28)), .085, lin("f0c23f") * random.uniform(.9, 1.08), squash=.85, n=7, bevel=0, ao=0)   # lemons
        else:
            for px in (-.26, .26):
                s.hull(ring_points((x + px, .78, -.40), (x + px, .95, -.40), .235, .146, 10) + [V((x + px, 1.06, -.40))], SALT if k == 0 else lin("e9c7c9"), bevel=0, ao=.1, jitter=.03)
        for lx in (-.42, .42):
            for z in (-.68, -.10):
                s.box((x + lx, .25, z), (.09, .5, .09), TIMBER[1], bevel=.01)
    for k in range(7):
        # Strings of onions off the beam.
        x = -1.5 + .5 * k
        s.tube((x, 2.78, -.86), (x, 2.32, -.86), .010, .010, ROPE, n=4, bevel=0, ao=0)
        for j in range(3):
            s.lump((x + .04 * (-1) ** j, 2.58 - .12 * j, -.86), .062, (lin("c98a4a") if k % 2 else lin("a34a55")) * random.uniform(.9, 1.1), squash=.95, n=6, bevel=0, ao=0)
    barrel(s, (1.45, 0, .8), .30, .8)
    basket(s, (-1.4, 0, .75), .30, .42, "salt")

# ---- street and quay -----------------------------------------------------------------------------------------------------
def cart(module):
    """A porter's cart with its bales; the handles point to -z."""
    s = Spot(module)
    s.box((0, .72, .15), (1.15, .10, 1.7), TIMBER[2], bevel=.02)
    for x in (-.52, .52):
        s.pole((x, .74, .9), (x * .92, .80, -1.55), .045)
        s.box((x * 1.06, .86, .15), (.06, .22, 1.65), TIMBER[0], bevel=.012)
        s.box((x * .8, .36, -.62), (.08, .72, .08), TIMBER[1], bevel=.012)
    s.pole((-.85, .58, .35), (.85, .58, .35), .05, IRON)
    for x in (-.78, .78):
        hub = lambda t, r, dx=0.: V((x + dx, .58 + sin(t) * r, .35 + cos(t) * r))
        for k in range(12):
            a, b = 2 * pi * k / 12, 2 * pi * (k + 1.03) / 12
            s.hull([hub(t, r, dx) for t in (a, b) for r in (.47, .57) for dx in (-.05, .05)], random.choice(TIMBER) * 1.1, bevel=.008, ao=0)
            s.tube(hub(a, .08), hub(a, .49), .03, .026, random.choice(TIMBER), n=5, bevel=0, ao=0)
        s.tube((x - .1, .58, .35), (x + .1, .58, .35), .11, .11, BRASS, n=10, bevel=.012, ao=0)
    for x, y, z, w in ((-.27, 1.05, -.22, .5), (.28, 1.05, -.22, .5), (-.27, 1.05, .52, .5), (.28, 1.05, .52, .5), (0, 1.55, .15, .56)):
        s.box((x, y, z), (w, .5, .68), SACK * random.uniform(.92, 1.05), turn=random.uniform(-4, 4), bevel=.07, ao=.18, edge=.06)
        for dz in (-.18, .18):
            s.box((x, y, z + dz), (w + .025, .525, .045), TIMBER[1], bevel=.01, ao=0)

def table(module):
    """Where the catch is cut: a bench, a bucket and a basket beside it."""
    s = Spot(module)
    s.box((0, .70, 0), (1.5, .09, .82), TIMBER[2], bevel=.02)
    for x in (-.62, .62):
        for z in (-.30, .30):
            s.box((x, .34, z), (.12, .68, .12), TIMBER[1], bevel=.015)
        s.box((x, .24, 0), (.08, .09, .6), TIMBER[0], bevel=.012)
    for x, z, a in ((-.30, .05, 80), (.10, -.12, 100), (.05, .20, 70)):
        fish(s, (x, .765, z), a, .62)
    s.box((.44, .765, .02), (.05, .02, .26), SILVER, turn=28, bevel=0, ao=0)
    s.box((.50, .77, .20), (.045, .035, .16), TIMBER[1], turn=28, bevel=0, ao=0)
    s.box((-.2, .24, .92), (1.1, .1, .42), TIMBER[0], bevel=.02)
    for x in (-.6, .2):
        s.box((x, .1, .92), (.12, .2, .36), TIMBER[1], bevel=.012)
    barrel(s, (1.18, 0, -.25), .27, .46, "water")
    basket(s, (1.15, 0, .55), .30, .36, "fish")

def baskets(module):
    s = Spot(module)
    for x, z, r, tall in ((-.62, .05, .38, .46), (.22, -.22, .42, .50), (.30, .72, .36, .44)):
        basket(s, (x, 0, z), r, tall, "salt")
    crate(s, (-.55, 0, .95), (.85, .52, .62), 12)
    s.box((-.55, .55, .95), (.80, .05, .58), TIMBER[2], turn=12, bevel=.01)
    s.lump((-.55, .72, .95), .20, SACK, squash=.8, n=10, bevel=.02)

def barrels(module):
    s = Spot(module)
    barrel(s, (-.40, 0, .1))
    barrel(s, (.36, 0, .28), .36, .98, "water")
    s.tube((.36, .98, .28), (.36, 1.18, .28), .17, .20, lin("5f8f9c"), n=10, bevel=.012, ao=0)
    # A wicker pot for lobsters.
    ribs = ((.02, .34), (.28, .33), (.50, .29), (.68, .20), (.76, .08))
    for k in range(12):
        a = 2 * pi * k / 12
        points = [V((-.05 + cos(a) * r, y, -.62 + sin(a) * r)) for y, r in ribs]
        for p, q in zip(points, points[1:]):
            s.tube(p, q, .016, .016, WICKER[k % 2], n=4, bevel=0, ao=0)
    for y, r in ((.03, .35), (.20, .345), (.37, .325), (.53, .28), (.68, .205), (.76, .09)):
        for k in range(12):
            a, b = 2 * pi * k / 12, 2 * pi * (k + 1.05) / 12
            s.tube((-.05 + cos(a) * r, y, -.62 + sin(a) * r), (-.05 + cos(b) * r, y, -.62 + sin(b) * r), .02, .02, WICKER[0], n=4, bevel=0, ao=0)

def pot(module):
    s = Spot(module)
    for a, b, ra, rb in ((0, .10, .20, .24), (.10, .42, .24, .40), (.42, .66, .40, .36), (.66, .74, .33, .34), (.74, .84, .41, .42)):
        s.tube((0, a, 0), (0, b, 0), ra, rb, CLAY * (1.12 if a > .7 else random.uniform(.95, 1.03)), n=14, bevel=.012, ao=.08, jitter=.03)
    s.tube((0, .82, 0), (0, .845, 0), .34, .34, DIRT, n=14, bevel=0, ao=0)

def winch(module):
    """The gate's great wheel."""
    s = Spot(module)
    s.stone((0, .55, .1), (1.9, 1.1, 1.2), chips=0, tint=QUOIN[0], bevel=.05)
    s.stone((0, 1.18, .1), (2.05, .2, 1.35), chips=0, tint=QUOIN[2], bevel=.03)
    def wheel(c, r, teeth, z, spokes=6, tint=BRASS):
        at = lambda a, q, dz: V(c) + V((cos(a) * q, sin(a) * q, z + dz))
        for k in range(teeth):
            a, b = 2 * pi * k / teeth, 2 * pi * (k + 1.02) / teeth
            s.hull([at(t, q, dz) for t in (a, b) for q in (r * .80, r) for dz in (-.10, .10)], tint * random.uniform(.9, 1.06), bevel=.012, ao=0, edge=.25)
            m, w = (a + b) / 2, pi / teeth * .5
            s.hull([at(t, q, dz) for t, q in ((m - w, r * .98), (m + w, r * .98), (m - w * .6, r * 1.13), (m + w * .6, r * 1.13)) for dz in (-.09, .09)], tint * 1.1, bevel=.008, ao=0)
        for k in range(spokes):
            a = 2 * pi * k / spokes
            s.tube(at(a, r * .2, 0), at(a, r * .84, 0), .06, .05, tint * .85, n=6, bevel=0, ao=0)
        disc(s, c, r * .42, z - .06, tint * .95, .10, n=20, edge=.3)
    wheel((0, 2.30, 0), 1.05, 18, -.25)
    disc(s, (0, 2.30, 0), .33, -.42, lin("5a4636"), .04, n=20)
    vee(s, (0, 2.30, 0), .30, -.45, BRASS_LIT)
    wheel((-1.18, 1.55, 0), .48, 10, -.18, 5, BRASS * .85)
    for x in (-.42, .42):
        s.box((x, 1.72, .28), (.18, 1.3, .3), TIMBER[1], bevel=.02)
    s.pole((0, 2.30, -.4), (0, 2.30, .75), .10, IRON)
    s.tube((0, 2.30, .25), (0, 2.30, .72), .34, .34, ROPE * .95, n=12, bevel=.02, ao=0)

def loft(sections, tint, module):
    """A skin over a row of loops, seen from both sides: two sheets a little apart, for Blender drops a second face on the same corners."""
    points, faces, colors, n = [V(p) for loop in sections for p in loop], [], [], len(sections[0])
    lean = [V((0, 0, 0)) for _ in points]
    for a in range(len(sections) - 1):
        for i in range(n - 1):
            p, q, r, s = a * n + i, a * n + i + 1, (a + 1) * n + i + 1, (a + 1) * n + i
            shade = tint * random.uniform(.9, 1.06)
            for f in ([p, q, r], [p, r, s]):                             # both sheets fold along the same line
                faces.append(f); colors.append(shade)
                for k in f:
                    lean[k] += (points[f[1]] - points[f[0]]).cross(points[f[2]] - points[f[0]])
    module.add(points, faces, colors)
    module.add([p - (d.normalized() if d.length > 1e-6 else d) * .025 for p, d in zip(points, lean)], [f[::-1] for f in faces], colors)

def boat(module):
    """7.6 m, bow to +z, origin on the water."""
    s = Spot(module)
    decks = ((-3.7, .75, 1.05), (-2.6, 1.10, .86), (-.6, 1.28, .74), (1.4, 1.12, .82), (2.9, .62, 1.08), (3.9, .04, 1.42))   # z, half width, rail height
    strakes = ((0., -.55, NAVY), (.45, -.40, NAVY * .8), (.74, -.05, NAVY), (.90, .28, NAVY * 1.12), (.97, .46, SAIL), (1.0, .82, NAVY), (1.04, 1.0, TIMBER[2]))
    for (q0, h0, _), (q1, h1, tint) in zip(strakes, strakes[1:]):
        for side in (-1, 1):
            loft([[V((side * w * q, (y + .55) * (h + .55) / 1.55 - .55, z)) for q, h in ((q0, h0), (q1, h1))] for z, w, y in decks], tint, module)
    for a, b in zip(decks, decks[1:]):
        for side in (-1, 1):
            s.hull([V((side * w * 1.04 + dx, y + dy, z)) for z, w, y in (a, b) for dx in (-.05, .05) for dy in (-.05, .05)], TIMBER[2] * 1.1, bevel=.012, ao=0)
    module.add([V((sx * w * .93, .22, z)) for z, w, y in decks for sx in (-1, 1)], [[k * 2, k * 2 + 2, k * 2 + 3, k * 2 + 1] for k in range(5)], [TIMBER[0] * (1.05 if k % 2 else .92) for k in range(5)])
    s.hull([V((sx * w, y, z)) for sx in (-1, 1) for w, y, z in ((.75, 0, -3.72), (.75, 1.05, -3.72), (.5, -.3, -3.66), (.7, 0, -3.62), (.7, 1.05, -3.62))], TIMBER[0], bevel=.02, ao=0)
    for z in (-2.3, .1, 2.0):
        s.box((0, .62, z), (2.0 if z < 1 else 1.5, .07, .34), TIMBER[2], bevel=.012)
    s.pole((0, .1, .75), (0, 5.4, .62), .075)
    s.pole((0, 1.35, .60), (.35, 1.55, -3.0), .05)
    s.pole((0, 5.0, .55), (.28, 3.6, -2.6), .045)
    sail = lambda u, v: V((0, 1.45, .55)).lerp(V((.33, 1.62, -2.9)), u).lerp(V((0, 4.95, .52)).lerp(V((.27, 3.62, -2.55)), u), v) + V((.42 * sin(pi * min(1, u * 1.1)) * sin(pi * v), 0, 0))
    faces = [[j * 7 + i, (j + 1) * 7 + i, (j + 1) * 7 + i + 1, j * 7 + i + 1] for j in range(8) for i in range(6)]
    for back in (0, 1):
        module.add([sail(i / 6, j / 8) + V((.06 * back, 0, 0)) for j in range(9) for i in range(7)], [f[::-1] for f in faces] if back else faces,
                   [(NAVY if (f[0] // 7) in (2, 4) else SAIL) * (.94 + .02 * (f[0] % 7)) for f in faces])
    for a, b in (((0, 5.35, .62), (0, 1.35, 3.8)), ((0, 5.2, .62), (1.2, .8, -.4)), ((0, 5.2, .62), (-1.2, .8, -.4)), ((.35, 1.55, -3.0), (0, 1.0, -3.6))):
        s.tube(a, b, .014, .014, ROPE * .8, n=4, bevel=0, ao=0)
    for z, w in ((-1.6, 1.30), (1.1, 1.2)):
        for side in (-1, 1):
            s.tube((side * w, .85, z), (side * (w + .06), .45, z), .014, .014, ROPE, n=4, bevel=0, ao=0)
            s.lump((side * (w + .10), .28, z), .16, SAIL, squash=1.3, n=9, bevel=0, ao=.1)
    basket(s, (.35, .24, -1.35), .32, .42, "fish")
    crate(s, (-.45, .24, -1.3), (.7, .4, .55), 8)

def gull(module):
    """Standing, facing +z."""
    s, orange = Spot(module), lin("e79a3c")
    s.hull(ring_points((0, .24, -.12), (0, .27, .06), .075, .10, 8) + [V((0, .25, -.30)), V((0, .33, .13))], SALT, bevel=0, ao=.15, jitter=.02)
    for x in (-1, 1):
        s.hull([V((x * .085, .30, .05)), V((x * .11, .25, .0)), V((x * .07, .22, -.12)), V((x * .03, .27, -.36)), V((x * .06, .32, -.05))], lin("8f9cab"), bevel=0, ao=0)
        s.tube((x * .035, 0, .0), (x * .035, .20, .0), .010, .010, orange, n=4, bevel=0, ao=0)
        s.box((x * .035, .008, .035), (.05, .014, .08), orange, bevel=0, ao=0)
        s.box((x * .056, .465, .175), (.012, .018, .018), DARK, bevel=0, ao=0)
    s.tube((0, .32, .09), (0, .43, .13), .055, .05, SALT, n=7, bevel=0, ao=0)
    s.lump((0, .45, .145), .068, SALT, squash=.95, n=9, bevel=0, ao=0, jitter=.02)
    s.hull([V((dx, .45 + dy, .20)) for dx in (-.02, .02) for dy in (-.018, .018)] + [V((0, .435, .31))], orange, bevel=0, ao=0)

def make(painted):
    made = []
    for name, build in (("StallFish", fish_stall), ("StallSalt", salt_stall), ("Cart", cart), ("Table", table), ("Baskets", baskets), ("Barrels", barrels), ("Pot", pot), ("Boat", boat), ("Winch", winch), ("Gull", gull)):
        module = Module("SM_" + name, painted)
        build(module)
        made.append(module)
    return made
