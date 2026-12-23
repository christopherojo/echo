"""Claude's Hookhand: the hollow echo of a foundry hand, after ChatGPT's docs/splashart/ashforge/fin-and-hook.png.

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
Nobody is in there: a leather hood, a mantle and an apron hang in the air on lilac smoke, with two brass gauntlets beside them.
The hook is a piece of its own ("HookhandHook", in the right hand), so the game can throw it; its chain runs behind the body.
Writes Hookhand.fbx, Hookhand_Animations.fbx, Hookhand.materials.json and Hookhand.blend.
"""
import sys
from pathlib import Path
sys.path[:0] = [str(Path(__file__).resolve().parents[1])]
from forgekit import *

ROOT = Path(__file__).resolve().parent
start("HH", "c79bff", 33)
LEATHER, HIDE, STRAP, VOID = lin("ad7a51"), lin("80594a"), lin("8f6345"), lin("251c33")
CLOTH, LILAC, PALE = lin("3b3047"), lin("a486d6"), lin("d3bdf5")

# ---- skeleton -------------------------------------------------------------------------------------------------------
CORE, COLLAR, CROWN, WAIST = V((0, 0, 1.16)), V((0, 0, 1.46)), V((0, .02, 1.74)), V((0, 0, 1.02))
GRIP, OPEN = V((.62, .34, 1.30)), V((-.60, .26, 1.16))                    # where the two hands hang at rest
SMOKE = [V((0, 0, .72)), V((.02, -.05, .42)), V((-.02, -.02, .10))]
FLAP = {"front": V((0, .17, .98)), "back": V((0, -.17, .98)), "right": V((.22, -.02, .98)), "left": V((-.22, -.02, .98))}
LINKS, LONG = 9, 2.05                                                      # bones of the chain, and its length
bones = [("root", (0, 0, 0), (0, 0, .2), None), ("body", CORE, CORE + Z * .25, "root"), ("hood", COLLAR, CROWN, "body")]
for n, c in FLAP.items():
    out = V((c.x, c.y, 0)).normalized()
    bones += [(f"{n}_0", c, c - Z * .24 + out * .03, "body"), (f"{n}_1", c - Z * .24 + out * .03, c - Z * .50 + out * .06, f"{n}_0")]
bones += [("smoke_0", SMOKE[0], SMOKE[1], "body"), ("smoke_1", SMOKE[1], SMOKE[2], "smoke_0")]
bones += [("hand_r", GRIP, GRIP + Y * .14, "root"), ("hand_l", OPEN, OPEN + Y * .14, "root")]
STEP = LONG / LINKS
LAY = [V((0, -3 + STEP * i, 0)) for i in range(LINKS + 1)]                  # the chain is modelled straight, out of the way
for i in range(LINKS):
    bones.append((f"chain_{i}", LAY[i], LAY[i + 1], "root"))
rig = skeleton(bones)
core, hood_, right, left = only("body"), only("hood"), only("hand_r"), only("hand_l")

def cloth(p):
    """The apron and the skirts hang from the waist in two lengths, front, back and sides."""
    a = V((p.x / .24, p.y / .19, 0))
    a = a.normalized() if a.length > .01 else Y
    parts = {"front": max(0, a.y) ** 2, "back": max(0, -a.y) ** 2, "right": max(0, a.x) ** 2, "left": max(0, -a.x) ** 2}
    down, low = ramp(1.02 - p.z, 0, .10), ramp(.80 - p.z, 0, .12)
    out = {"body": 1 - down}
    for n, w in parts.items():
        if w > .02:
            out[n + "_0"], out[n + "_1"] = w * down * (1 - low), w * down * low
    whole = sum(out.values())
    return {k: v / whole for k, v in out.items() if v / whole > .004}
def fog(p):
    w = mix({"body": 1}, {"smoke_0": 1}, ramp(.82 - p.z, 0, .16))
    return mix(w, {"smoke_1": 1}, ramp(.48 - p.z, 0, .14))
aged = lambda c, k=1.: (lambda p: c * (k * (1 + .26 * noise.noise(V((p.x * 6, p.y * 6, p.z * 5))) + .14 * noise.noise(V(p) * 21))))

# ---- the smoke and what little there is inside ---------------------------------------------------------------------------
rings([oval((0, y, z), rx, ry, 12, .1, rough=.03) for z, y, rx, ry in reversed(((1.50, .0, .10, .09), (1.40, .0, .185, .125), (1.22, .0, .200, .140), (1.02, .0, .175, .130), (.80, -.01, .165, .125), (.60, -.02, .125, .100), (.44, -.03, .070, .060), (.34, -.03, .020, .020)))],
      lambda p: CLOTH.lerp(LILAC * .8, clamp(ramp(.80 - p.z, 0, .40))), lambda p: mix(core(p), fog(p), ramp(.95 - p.z, 0, .1)), bevel=0, tone=(.66, 1.05))
def curl(path, thick, tint, weight, glow=False, n=8):
    """A lick of smoke: fat in the middle, drawn out to nothing."""
    m = len(path) - 1
    tube(path, [max(.003, thick * sin(pi * (k + .25) / (m + .5)) ** .8) for k in range(m + 1)], tint, weight, n=n, flat=.55, bevel=0, tone=(.84, 1.10), **({"mat": "glow", "jitter": 0} if glow else {}))
for j in range(7):
    a0, r0, spin = j * 2 * pi / 7, random.uniform(.10, .17), random.uniform(1.2, 2.4) * (1 if j % 3 else -1)
    path = []
    for t in steps(0, 1, 18):
        a, r = a0 + spin * t, r0 * (1 - .35 * t) + .13 * sin(pi * t)
        path.append(V((cos(a) * r, sin(a) * r * .85 - .02, .78 - .74 * t + .05 * sin(t * 7 + j))))
    curl(path, random.uniform(.028, .048), (PALE if j % 2 else LILAC), fog)
for s in (-1, 1):
    # It comes out where the arms would have been.
    for k in range(3):
        base = V((s * .24, .02 * k, 1.30 - .03 * k))
        curl([base + V((s * (.05 + .20 * t) , .05 * sin(t * 5 + k * 2) + .03, .07 * sin(t * 6 + k) - .10 * t * (k - 1))) for t in steps(0, 1, 14)], .028, PALE if k % 2 else LILAC, core)

# ---- the hood --------------------------------------------------------------------------------------------------------------
def cowl_at(v, th, out=0.):
    """v: 0 the rim round the face, 1 the back of the head; th: degrees from the crown, down to the collar on either side."""
    a = radians(th)
    y = .215 - .40 * v
    wide, high = .178 * (1 - .12 * v ** 3) * (1 - .93 * (max(0, v - .66) / .34) ** 2), .235 * (1 - .14 * v ** 2) * (1 - .93 * (max(0, v - .66) / .34) ** 2)
    peak = .050 * (1 - v) ** 2 * max(0, cos(a)) ** 3
    c = V((0, y - .10 * (1 - v) * max(0, -cos(a) + .1), 1.665 + peak - .045 * v ** 2))
    n = V((sin(a), -.25 + .0 * v if v < .6 else -.9, cos(a))).normalized()
    fold = .010 * sin(th * .11 + v * 5) * (1 - v)
    return c + V((sin(a) * (wide + out + fold), 0, cos(a) * (high + out))), n
rows, cols = steps(0, 1, 9), steps(-146, 146, 18)
sheet([[cowl_at(v, th) for th in cols] for v in steps(0, 1, 12)], aged(HIDE, 1.06), lambda p: mix({"body": 1}, {"hood": 1}, ramp(p.z, 1.40, 1.54)), .020, False, tone=(.66, 1.12), jitter=.03)
tube([cowl_at(0, th, .004)[0] + Y * .004 for th in steps(-146, 146, 22)], [.0165] * 23, aged(LEATHER), hood_, n=6, bevel=0, tone=(.7, 1.15))
for th in steps(-120, 120, 12):
    stud(cowl_at(.10, th, .010)[0], cowl_at(.10, th)[1], .009, BRASS_LIT, hood_)
ball((0, -.01, 1.665), .150, VOID, hood_, 10, tone=(.75, 1.0), jitter=.01)
rings([oval((0, .05, z), rx, ry, 10) for z, rx, ry in ((1.40, .11, .09), (1.50, .115, .10), (1.60, .11, .09))], VOID, hood_, bevel=0, tone=(.75, 1.))
# Two sparks where eyes would be, and the breath that leaves it.
for s in (-1, 1):
    hull([V((s * .055 + x, .128 + y, 1.675 + z)) for x, y, z in ((-.024, .010, -s * .004), (.024, .010, s * .004), (0, .012, .014), (0, .012, -.012), (0, .022, 0), (0, 0, 0))], GLOW, hood_, bevel=0, mat="glow", tone=(1, 1), jitter=0)
for k, (up_, thick, tint) in enumerate(((.20, .030, PALE), (.05, .022, LILAC))):
    curl([V((.02 + .36 * t, .12 + .05 * sin(t * 4 + k), 1.60 - .05 * k + up_ * t + .040 * sin(t * 7.5 + k * 2) * min(1, t * 3))) for t in steps(0, 1, 18)], thick, tint, hood_)

# ---- the mantle --------------------------------------------------------------------------------------------------------------
def mantle(v, th, out=0.):
    a = radians(th)
    r = .115 + .245 * v ** .75
    sag = .030 * sin(th * .105 + 1.2) * v + .012 * sin(th * .31) * v
    over = abs(cos(a)) ** 1.5                                                # it stands out over the shoulders
    p = V((cos(a) * (r * (1 + .10 * over)), sin(a) * (r * .80), 1.495 - .055 * v - .185 * v ** 2.2 + .050 * over * v + sag))
    return p + V((cos(a), sin(a), .6)).normalized() * out, V((cos(a), sin(a), .85)).normalized()
round_ = [360 * k / 26 for k in range(26)]
sheet([[mantle(v + (random.uniform(-.05, .03) if v == 1 else 0), th) for th in round_] for v in steps(0, 1, 5)], aged(HIDE), core, .018, True, tone=(.64, 1.12), jitter=.035)
rings([[mantle(1, th, .004)[0] + V((cos(radians(th)) * dr, sin(radians(th)) * dr, dz)) for dr, dz in ((-.012, -.010), (.012, -.012), (.013, .010), (-.010, .012))] for th in round_], aged(LEATHER, .95), core, closed=True, bevel=0, tone=(.66, 1.16))

# ---- the apron ---------------------------------------------------------------------------------------------------------------
def bib(v, u, out=0.):
    """v: 0 the top of the bib, .42 the waist, 1 the hem; u: -1..1 across. It wraps round the hollow and flares."""
    if v < .42:
        t = v / .42
        half, z, rx, ry = .135 + .105 * t ** 1.6, 1.36 - .34 * t, .235 + .010 * t, .185
        reach = half / rx
    else:
        t = (v - .42) / .58
        half, z, rx, ry = .240 + .12 * t, 1.02 - .56 * t, .245 + .11 * t, .185 + .125 * t
        reach = 1.32
    a = u * reach
    n = V((sin(a) / rx, cos(a) / ry, .12)).normalized()
    ripple = .016 * sin(u * 7 + v * 3) * max(0, v - .42)
    return V((sin(a) * (rx + ripple), cos(a) * (ry + ripple) + .012, z)) + n * out, n
def leather(p):
    # Scorched toward the hem, polished where hands have wiped it.
    burnt = clamp(ramp(.62 - p.z + .06 * noise.noise(V(p) * 8), 0, .16))
    return aged(LEATHER)(p).lerp(SOOT, .55 * burnt)
cols = steps(-1, 1, 14)
ragged = [0 if k % 3 == 1 else random.uniform(.02, .11) for k in range(15)]
grid = [[bib(v - (ragged[k] if v == 1 else ragged[k] * .4 if v > .9 else 0), u) for k, u in enumerate(cols)] for v in steps(0, 1, 12)]
sheet(grid, leather, cloth, .016, False, holes=((11, 3), (10, 11), (11, 11)), tone=(.68, 1.12), jitter=.03)
edge = lambda k: [bib(v, k, .003)[0] for v in steps(0, .97, 10)]
for path in (edge(-1), edge(1), [bib(0, u, .003)[0] for u in cols]):
    tube(path, [.0125] * len(path), aged(STRAP, 1.1), cloth, n=5, bevel=0, tone=(.7, 1.15))
for v in steps(.05, .90, 13):
    for u in (-.90, .90):
        p, n = bib(v, u, .004)
        stud(p, n, .0065, BRASS, cloth, jitter=.02)
# Straps over the shoulders with two big studs, and a belt.
for s in (-1, 1):
    path = [bib(.045, s * .72, .012)[0], V((s * .118, .200, 1.42)), V((s * .122, .125, 1.505)), V((s * .115, -.02, 1.525)), V((s * .10, -.15, 1.44))]
    ribbon(path, (.050, .050, .046, .044, .044), .012, aged(STRAP, 1.05), core, tone=(.7, 1.12))
    p, n = bib(.05, s * .72, .016)
    stud(p, n, .029, BRASS_LIT, core)
    stud(V((s * .121, .166, 1.468)), (s * .1, .8, .6), .020, BRASS_LIT, core)
band((0, .004, 1.025), Z, .20, .262, .024, aged(STRAP, .85), cloth, 18, 0, .80, bevel=.003, tone=(.66, 1.12))
p, n = bib(.40, .55, .018)
hull([p + V((x, n.y * d, z)) for x in (-.034, .034) for z in (-.032, .032) for d in (-.004, .016)], BRASS, cloth, **metal)
# A pocket with two pairs of tongs in it.
def on(u, z, out=0.):
    return bib(.42 + (1.02 - z) / .56 * .58, u, out)[0]
hull([on(u, z, d) for u in (-.52, .02) for z in (.905, .735) for d in (.004, .030)] + [on(-.25, .72, .032), on(-.25, .90, .034)], aged(STRAP, 1.08), cloth, bevel=.006, tone=(.7, 1.14), edge=.2)
tube([on(u, .905, .032) for u in steps(-.54, .04, 5)], [.011] * 6, aged(LEATHER, 1.1), cloth, n=5, bevel=0)
for u, tilt in ((-.38, -.10), (-.16, .12)):
    for q in (-1, 1):
        c = on(u + q * .055, .965, .022)
        band(c + X * tilt * .2, Y + X * .2 * q, .013, .024, .006, worn(IRON, 20) if q > 0 else IRON * 1.25, cloth, 9, bevel=0)
        tube([c - Z * .022, on(u, .90, .020)], (.007, .009), IRON, cloth, n=5, bevel=0)

# Torn skirts behind and at the sides.
for a, bottom, wide in ((188, .60, .20), (214, .44, .20), (242, .55, .19), (270, .38, .21), (298, .52, .19), (326, .46, .20), (352, .62, .20)):
    out, side = V((cos(radians(a)), sin(radians(a)), 0)), V((-sin(radians(a)), cos(radians(a)), 0))
    grid, jag = [], [random.uniform(0, .13) if k % 2 else 0 for k in range(5)]
    for t in steps(0, 1, 5):
        r = V((out.x * (.232 + .13 * t), out.y * (.182 + .13 * t), 1.03 + (bottom - 1.03) * t))
        grid.append([(r + side * wide * u * (1 + .25 * t) - out * abs(u) * .03 + out * .012 * sin(u * 8 + a) * t + Z * (jag[k] if t == 1 else 0), out) for k, u in enumerate(steps(-.5, .5, 4))])
    sheet(grid, lambda p, k=random.uniform(.82, 1.05): aged(HIDE, k)(p).lerp(SOOT, .5 * clamp(ramp(.62 - p.z, 0, .2))), cloth, .012, False, tone=(.62, 1.08), jitter=.04)

# ---- gauntlets -----------------------------------------------------------------------------------------------------------------
brass = worn(BRASS, 11, .3)
def gauntlet(at_, s, weight, bend, spread):
    """Fingers reach along +Y, the back of the hand is up. s: which side the thumb is on. bend: how far each joint curls."""
    q = lambda x, y, z: at_ + V((s * x, y, z)) * 1.28
    lathe(q(0, -.235, 0), Y, ((0, .078), (.012, .094), (.034, .094), (.040, .080)), worn(IRON, 12), weight, 14, tone=(.6, 1.15))
    lathe(q(0, -.19, 0), Y, ((0, .074), (.05, .078), (.105, .064), (.150, .060)), brass, weight, 14, tone=(.58, 1.22))
    lathe(q(0, -.232, 0), Y, ((-.004, .030), (.004, .072)), VOID, weight, 12)
    for y, r in ((-.150, .066), (-.085, .054)):
        band(q(0, y, 0), Y, .040 * 1.28, r * 1.28, .009, BRASS_LIT, weight, 14, bevel=.002)
    hull([q(x, y, z) for x, y, z in ((-.048, -.075, .030), (.048, -.075, .030), (-.056, .030, .034), (.056, .030, .034), (0, -.02, .048), (-.046, -.075, -.028), (.046, -.075, -.028), (-.054, .032, -.026), (.054, .032, -.026))], brass, weight, bevel=.008, tone=(.60, 1.2), edge=.2)
    for x in (-.026, .010, .042):
        stud(q(x, -.012, .044), Z, .010, BRASS_LIT, weight)
    for k, (x, long) in enumerate(((-.044, .82), (-.015, 1.), (.015, .97), (.044, .80))):
        # Three joints, each a chamfered box and a knuckle.
        p, a, fan = q(x, .036, .008), 0., radians(spread * (k - 1.5))
        for size, down, r in ((.052, bend[0], .0155), (.042, bend[1], .0145), (.034, bend[2], .0125)):
            a += radians(down)
            d = V((s * sin(fan) * cos(a), cos(fan) * cos(a), -sin(a)))
            u = V((s * cos(fan), -sin(fan), 0))
            w = u.cross(d) * (1 if s > 0 else -1)
            l = size * long * 1.28
            hull([p + d * e + u * r * 1.28 * i + w * r * 1.22 * j for e, g in ((.10 * l, 1.), (.92 * l, .92)) for i in (-g, g) for j in (-g, g)] + [p + d * l * .5 + w * r * 1.65], brass, weight, bevel=.004, tone=(.60, 1.22), edge=.2)
            ball(p, r * 1.36, worn(IRON, 14), weight, 7)
            p = p + d * l
    # The thumb crosses in front of the palm.
    p, turnin = q(-.052, -.030, -.012), bend[3]
    d0 = V((-s * .75, .62, -.22)).normalized()
    d1 = d0.lerp(V((s * .55, .65, -.55)).normalized(), turnin).normalized()
    for d, l in ((d0, .062), (d1, .058)):
        u = d.cross(Z).normalized()
        w = u.cross(d)
        hull([p + d * e * 1.28 + u * .022 * i * g + w * .021 * j * g for e, g in ((.004, 1.), (l * .92, .86)) for i in (-1, 1) for j in (-1, 1)], brass, weight, bevel=.004, tone=(.60, 1.22), edge=.2)
        ball(p, .022, worn(IRON, 14), weight, 7)
        p = p + d * l * 1.28
gauntlet(GRIP, 1, right, (58, 88, 62, 1.), 0)
gauntlet(OPEN, -1, left, (14, 24, 26, .1), 9)

# ---- the hook: a piece of its own, held in the fist, its point forward -----------------------------------------------------------
G = GRIP + V((0, .085, -.050))                                                # the middle of the fist
HOOK = dict(into=WEAPON)
iron = worn(IRON * 1.02, 13, .35)
tube([G + X * -.115, G + X * .125], (.021, .021), aged(SOOT, 1.6), None, n=8, bevel=0, **HOOK)
for x in (-.105, .118):
    band(G + X * x, X, .012, .034, .010, BRASS, None, 10, bevel=.002, **HOOK)
link(G + X * -.165, X, Y, .115, .015, iron, None)
WEAPON.append(BODY.pop())
# From the end of the grip it goes out to the side, forward and back on itself: a big C with a barb.
arc = [G + X * .125, G + V((.20, .01, 0)), G + V((.275, .060, 0)), G + V((.325, .150, 0)), G + V((.325, .255, 0)), G + V((.270, .345, 0)), G + V((.175, .385, 0)), G + V((.075, .365, 0)), G + V((.010, .300, 0)), G + V((-.015, .215, 0))]
size = [.024, .027, .034, .042, .046, .045, .040, .031, .020, .003]
loops = []
for i, (p, r) in enumerate(zip(arc, size)):
    d = (arc[min(i + 1, len(arc) - 1)] - arc[max(i - 1, 0)]).normalized()
    u = d.cross(Z).normalized()
    # A blunt back outside, an edge inside.
    loops.append([p + u * r * a + Z * r * b for a, b in ((1.05, .42), (.45, .74), (-.45, .62), (-1.20, .0), (-.45, -.62), (.45, -.74), (1.05, -.42))])
rings(loops, iron, None, bevel=.003, tone=(.56, 1.25), edge=.34, jitter=.05, **HOOK)
hull([arc[8] + V(q) for q in ((.004, .0, .014), (.004, .0, -.014), (.070, -.020, 0), (.012, -.050, .008), (.012, -.050, -.008))], iron, None, bevel=.002, tone=(.6, 1.3), **HOOK)
# ---- the chain: straight for now, each bone carries its own links -----------------------------------------------------------------
per = 2
for i in range(LINKS):
    for j in range(per):
        c = LAY[i].lerp(LAY[i + 1], (j + .5) / per)
        link(c, Y, X if j % 2 else Z, STEP / per * 1.42, .0145, worn(IRON, 20), only(f"chain_{i}"))

# ---- poses ---------------------------------------------------------------------------------------------------------------------
HANDS = ("rx", "ry", "rz", "rp", "rr", "rt", "lx", "ly", "lz", "lp", "lr", "lt")
BASE = dict(x=0., y=0., z=0., pitch=0., roll=0., yaw=0., nod=0., look=0., tip=0., sway=0., flare=0., drift=0., lag=0., smoke=0., slack=0., fall=0., **{k: 0. for k in HANDS})
def catenary(a, b, long, behind):
    """The chain between two hands: a parabola of the given length that passes behind the body."""
    span = (b - a).length
    def points(sag, n=60):
        out = []
        for k in range(n + 1):
            t = k / n
            q = 4 * t * (1 - t)
            out.append(a.lerp(b, t) + V((0, -behind * q ** .8, -sag * q)))
        return out
    size = lambda ps: sum((q - p).length for p, q in zip(ps, ps[1:]))
    lo, hi = 0., 2.
    if size(points(0)) < long:
        for _ in range(22):
            mid = (lo + hi) / 2
            lo, hi = (mid, hi) if size(points(mid)) < long else (lo, mid)
    ps = points(lo)
    whole, out, run, k = size(ps), [ps[0]], 0., 1
    for p, q in zip(ps, ps[1:]):
        run += (q - p).length
        while k <= LINKS and run >= whole * k / LINKS - 1e-6:
            out.append(q)
            k += 1
    while len(out) <= LINKS:
        out.append(ps[-1])
    return out
def hand(c, p, k, q):
    """k: r or l. The hand floats at an offset from its rest, pitched up, rolled and turned about its own middle."""
    m = move(V((p[k + "x"] * q, p[k + "y"], p[k + "z"]))) @ turn(c, -p[k + "t"] * q, "Z") @ turn(c, p[k + "p"], "X") @ turn(c, p[k + "r"] * q, "Y")
    return m
def solve(p):
    d = {"root": Matrix()}
    d["body"] = B = move((p["x"], p["y"], p["z"])) @ turn(CORE, -p["yaw"], "Z") @ turn(CORE, p["pitch"], "X") @ turn(CORE, p["roll"], "Y")
    d["hood"] = B @ turn(COLLAR, -p["look"], "Z") @ turn(COLLAR, -p["nod"], "X") @ turn(COLLAR, p["tip"], "Y")
    for n, c in FLAP.items():
        # Cloth trails: lag swings all of it back, flare lifts each side outward.
        o = V((c.x, c.y, 0)).normalized()
        axis = "X" if n in ("front", "back") else "Y"
        out = p["flare"] * (o.y if axis == "X" else -o.x)
        swing = -p["lag"] if axis == "X" else 0
        wave = p["sway"] * (1 if n in ("front", "right") else -.7)
        a = d[f"{n}_0"] = B @ turn(c, out * .6 + swing * .5 + wave * .4, axis)
        d[f"{n}_1"] = a @ turn(c - Z * .24, out * .5 + swing * .7 + wave, axis)
    s = d["smoke_0"] = B @ turn(SMOKE[0], -p["lag"] * .8 + p["smoke"], "X") @ turn(SMOKE[0], p["drift"], "Y") @ turn(SMOKE[0], p["drift"] * 1.6, "Z")
    d["smoke_1"] = s @ turn(SMOKE[1], -p["lag"] * .7 - p["smoke"], "X") @ turn(SMOKE[1], -p["drift"] * 1.4, "Y")
    R, L = hand(GRIP, p, "r", 1), hand(OPEN, p, "l", -1)
    d["hand_r"], d["hand_l"] = R, L
    a, b = R @ (G + X * -.21), L @ (OPEN + V((0, -.27, -.03)))
    line = catenary(a, b, LONG * (1 - p["slack"]), .34)
    line = [V((q.x, q.y, max(q.z, .03))) for q in line]
    for i in range(LINKS):
        way = (line[i + 1] - line[i])
        fault("chain stretched", way.length - STEP * 1.25)
        t = way.normalized() if way.length > 1e-4 else Y
        u = t.cross(Z if abs(t.z) < .96 else X).normalized()
        w = u.cross(t)
        # Bone y runs along the chain.
        d[f"chain_{i}"] = move(line[i]) @ Matrix((u, t, w)).transposed().to_4x4() @ move(-LAY[i])
    return d
make = lambda name, *keys, also=None: clip(name, BASE, solve, *keys, also=also)
both = lambda *parts: {k: sum(p.get(k, 0) for p in parts) for k in set().union(*parts)}
def hover(loop, size=1.):
    def f_(f):
        a = 2 * pi * f / loop
        return {"z": .035 * sin(a) * size, "x": .015 * sin(a + 1) * size, "roll": 1.6 * sin(a + .6), "sway": 6 * sin(a - .8), "drift": 10 * sin(a - 1.2), "smoke": 7 * cos(a), "rz": .030 * sin(a - .7) * size, "lz": .034 * sin(a - 1.5) * size, "lr": 6 * sin(a - .4), "rr": 4 * sin(a), "look": 4 * sin(a + 2)}
    return f_

READY = dict(rx=-.02, rz=.14, rp=34., rr=-20., lz=-.02, lp=-6., lr=18.)
# The hook goes up and back over its head; the other hand points down the line it is going to take.
RAISED = dict(y=-.10, z=.10, pitch=9., yaw=22., look=-20., nod=4., lag=-10., flare=10., rx=-.16, ry=-.42, rz=.62, rp=74., rr=-24., rt=-12., lx=-.12, ly=.38, lz=.06, lp=4., lr=60., lt=16.)
THROWN = dict(y=.16, z=-.10, pitch=-20., yaw=-24., look=18., nod=8., lag=26., flare=6., rx=-.24, ry=.46, rz=.02, rp=-6., rr=-60., rt=14., lx=.10, ly=-.24, lz=-.10, lp=-22., lr=10., lt=-10.)
# The cut: from far out on its right, flat across.
COCKED = dict(y=-.08, z=-.06, pitch=2., yaw=46., look=-38., nod=4., lag=-6., flare=8., rx=.10, ry=-.44, rz=-.08, rp=0., rr=18., rt=62., lx=-.20, ly=.30, lz=.0, lr=30., lt=20.)
SWEPT = dict(y=.12, z=-.08, pitch=-8., yaw=-52., look=34., nod=6., lag=16., flare=20., rx=-.86, ry=.36, rz=-.14, rp=0., rr=-6., rt=-84., lx=.14, ly=-.30, lz=.02, lr=0., lt=-24.)
CLIPS = [
    make("Idle", (0, "line", READY), (70, "line", {}), also=hover(70)),
    make("Move", (0, "line", dict(READY, pitch=-13., lag=30., nod=-6., ly=-.08, ry=-.06, y=.03)), (40, "line", {}), also=hover(40, .8)),
    make("Windup", (0, "line", READY), (8, "out", dict(z=-.05, pitch=-4., rx=.06, ry=-.10, rz=-.06, rr=10., ly=.16, lr=40.)), (17, "inout", RAISED), (30, "line", dict(rz=.66, rp=82., pitch=11., z=.13, lag=-13.)), also=lambda f: {"rt": 5 * sin(f * 1.7) * clamp((f - 17) / 6), "sway": 5 * sin(f * .5)}),
    make("Strike", (0, "line", dict(RAISED, rz=.66, rp=82.)), (4, "out", THROWN), (9, "line", dict(y=.18, lag=16.))),
    # It leans on the chain and hauls, hand over hand.
    make("Recover", (0, "line", dict(THROWN, y=.18, lag=16.)), (7, "inout", dict(y=-.06, pitch=8., yaw=6., look=0., nod=-4., lag=0., rx=-.20, ry=.16, rz=-.08, rp=8., lx=.22, ly=.20, lz=-.04, lt=-20.)), (14, "inout", dict(y=-.12, pitch=13., yaw=22., rx=-.05, ry=-.18, rz=.02, lx=.10, ly=.34)),
         (20, "inout", dict(y=-.05, pitch=6., yaw=-6., rx=-.18, ry=.18, lx=.20, ly=.06)), (27, "inout", dict(y=-.12, pitch=13., yaw=18., rx=.0, ry=-.16, lx=.06, ly=.28)), (36, "inout", BASE), (40, "inout", READY)),
    make("Cut_Windup", (0, "line", READY), (12, "inout", COCKED), (20, "line", dict(yaw=50., ry=-.48)), also=lambda f: {"sway": 5 * sin(f * .5)}),
    make("Cut", (0, "line", dict(COCKED, yaw=50., ry=-.48)), (3, "in", dict(COCKED, yaw=0., rx=-.10, ry=.42, rt=-4., look=0., lag=8., flare=24., ly=0.)), (6, "out", SWEPT)),
    make("Cut_Recover", (0, "line", SWEPT), (5, "out", dict(yaw=-62., rx=-.92, ry=.22, roll=-9., flare=12.)), (14, "inout", dict(yaw=-30., rx=-.55, ry=.16, rz=-.20, roll=6., lag=0., nod=14.)), (24, "inout", READY)),
    make("Stagger", (0, "line", READY), (2, "out", dict(y=-.14, pitch=15., roll=7., nod=-18., lag=-20., flare=14., rx=.10, ry=-.10, rz=.14, lx=.10, ly=-.08, lz=.12)), (6, "inout", dict(y=-.06, pitch=-3., nod=10., lag=8.)), (12, "spring", READY)),
    # The empty clothes blow up like a sail and fold, the hands knocked wide.
    make("Stagger_Heavy", (0, "line", READY), (4, "out", dict(y=-.24, z=.10, pitch=30., roll=14., nod=-34., tip=12., lag=-42., flare=44., rx=.26, ry=-.22, rz=.24, rr=50., lx=.24, ly=-.20, lz=.26, lr=-30.)), (10, "inout", dict(y=-.20, z=-.10, pitch=-18., roll=-6., nod=26., lag=18., flare=8., rx=.10, ry=.06, rz=-.34, lx=.06, ly=.04, lz=-.30)), (20, "spring", READY)),
    # The hook drags it down by the chain.
    make("Parried", (0, "line", THROWN), (4, "out", dict(y=-.16, z=.12, pitch=32., yaw=30., roll=-12., nod=-30., lag=-40., flare=34., rx=.30, ry=-.30, rz=.44, rp=60., lx=.24, ly=-.22, lz=.20)), (12, "in", dict(y=-.05, z=-.40, pitch=-24., yaw=8., roll=5., nod=30., lag=10., flare=22., rx=.04, ry=.02, rz=-1.02, rp=-10., rr=20., lx=.02, ly=.08, lz=-.86, lp=-16.)),
         (15, "out", dict(z=-.34)), (34, "line", dict(z=-.36, nod=24.)), (48, "inout", READY), also=lambda f: {"look": 14 * sin(f * .5) * clamp((f - 12) / 5) * clamp((38 - f) / 6), "tip": 8 * sin(f * .5 + 1) * clamp((f - 12) / 5) * clamp((38 - f) / 6)}),
    # A smash from above lands on the chain, held up between both hands.
    make("Catch", (0, "line", dict(READY, rz=.50, rx=-.10, ry=-.10, lz=.62, lx=-.10, ly=-.02, slack=.36)), (2, "out", dict(z=-.16, pitch=6., nod=-14., rz=.32, lz=.44, flare=26.)), (6, "out", dict(z=-.06, rz=.50, lz=.62)), (13, "inout", dict(READY, slack=0., z=0.))),
    # The smoke goes out from under it: the gauntlets drop, the clothes sink into a heap.
    make("Death", (0, "line", READY), (4, "out", dict(y=-.12, z=.14, pitch=20., nod=-30., lag=-24., flare=40., rx=.14, rz=.20, lx=.14, lz=.22)), (11, "in", dict(rz=-1.14, rp=-14., rr=30., rx=.12, ry=.02, z=.02, pitch=4., flare=20.)), (13, "in", dict(lz=-1.02, lp=-20., lr=-40., lx=.10, z=-.12)),
         (22, "in", dict(z=-.78, y=0., pitch=-22., roll=9., nod=30., tip=14., flare=66., lag=-10., fall=1.)), (26, "out", dict(z=-.74, flare=72.)), (50, "line", dict(z=-.80, nod=38.))),
]
body, hook = finish(ROOT, "Hookhand", rig, "HookhandBody", "HookhandHook", actions=CLIPS, strength=1.9)
span = body.data.vertices
print("SIZE x", [round(f(v.co.x for v in span), 3) for f in (min, max)], "z", [round(f(v.co.z for v in span), 3) for f in (min, max)])
if PREVIEW:
    view = Preview(rig, (body, hook), (640, 640), line=.004)
    snow_ground("b89a92")
    def look(name, clip_, frame, yaw, scale=2.9, focus=(0, 0, 1.05), lift=.25):
        view.pose(clip_, frame)
        view.shot(name, yaw, focus, scale, lift)
    look("a_front", "Idle", 1, 10)
    look("a_34", "Idle", 1, 40)
    look("a_side", "Idle", 1, 90)
    look("a_back", "Idle", 1, 200)
    look("a_head", "Idle", 1, 25, 1.0, (0, 0, 1.55), .15)
    look("a_hand", "Idle", 1, 30, 1.1, (.55, .35, 1.42), .3)
    look("a_apron", "Idle", 1, 0, 1.2, (0, 0, .85), .1)
    look("a_game", "Idle", 1, 30, 4.2, (0, 0, .9), 1.2)
    for k, (c, f) in enumerate((("Move", 1), ("Windup", 9), ("Windup", 28), ("Strike", 5), ("Recover", 8), ("Recover", 15), ("Cut_Windup", 19), ("Cut", 4), ("Cut", 7), ("Cut_Recover", 14), ("Stagger", 3), ("Stagger_Heavy", 5), ("Parried", 5), ("Parried", 20), ("Catch", 3), ("Death", 5), ("Death", 14), ("Death", 50))):
        look(f"c_{k:02}{c}", c, f, 55, 3.4)
lowest(rig, body, CLIPS, -.75, skip=("smoke_0", "smoke_1", "front_1", "back_1", "left_1", "right_1"))
reopened(ROOT, "Hookhand", ("root", "body", "hood", "hand_r", "hand_l", "chain_8"), ("Idle", "Move", "Windup", "Strike", "Recover", "Cut_Windup", "Cut", "Cut_Recover", "Stagger", "Stagger_Heavy", "Parried", "Catch", "Death"))
