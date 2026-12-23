"""Claude's quay crab: the customs house's small tide-machine, with its own skeleton and clips.

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
A low domed shell strapped like a sealed customs chest, six wooden legs with brass joints, eyes on stalks. The right claw
is a brass seal press (thrusts and stamps), the left a long flat hook (sweeps). It follows docs/splashart/39-customs-machine.png.
Writes QuayCrab.fbx, QuayCrab_Animations.fbx, QuayCrab.materials.json and QuayCrab.blend. The bones "press" and "pincer"
are the tips of the two claws. The clips stay in place; the game moves the root.
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from toonkit import *

ROOT = Path(__file__).resolve().parent
start("QC", "ffe2a6", 71)
NAVY, BRASS, BRONZE, BRIGHT = lin("2b4a86"), lin("dca956"), lin("905a33"), lin("ffe097")
CREAM, WOOD, DARK = lin("efe2cd"), lin("744636"), lin("4c3330")
metal = dict(bevel=.004, tone=(.70, 1.06), edge=.16, jitter=.04)
plain = dict(metal, bevel=0)
enamel = dict(bevel=.006, tone=(.80, 1.16), edge=.30, jitter=.05)
grain = lambda p: WOOD * (1.02 + .5 * noise.noise(V((p.x * 15, p.y * 15, p.z * 6))))
def worn(tint, size=13):
    """Rubbed metal: uneven, with darker patches."""
    return lambda p: tint * (.97 + .30 * noise.noise(p * size) - .16 * max(0, ramp(noise.noise(p * 7 + V((3, 5, 1))), .12, .45)))
X, Y, Z = V((1, 0, 0)), V((0, 1, 0)), V((0, 0, 1))

# ---- the shell's shape: a squarish dome whose lines run front to back like the straps of a chest ------------------------------
A, B, H, Z0, E1, E2 = .345, .300, .275, .385, .80, .85
pw = lambda v, e: math.copysign(abs(v) ** e, v)
def dome(th, ph, out=0.):
    """th: degrees to the right of the middle line; ph: degrees from the top towards the front. Gives point and normal."""
    s, c, q, k = sin(radians(th)), cos(radians(th)), sin(radians(ph)), cos(radians(ph))
    p = V((A * pw(s, E1), B * pw(c, E1) * pw(q, E2), Z0 + H * pw(c, E1) * pw(k, E2)))
    n = V((pw(s, 2 - E1) / A, pw(c, 2 - E1) * pw(q, 2 - E2) / B, pw(c, 2 - E1) * pw(k, 2 - E2) / H)).normalized()
    return p + n * out, n
def crown(x, y):
    """Height of the dome above a point near its top."""
    return Z0 + H * max(0, (1 - abs(x / A) ** (2 / E1)) ** (E1 / E2) - abs(y / B) ** (2 / E2)) ** (E2 / 2)
def outline(o, z, n=30):
    return [V(((A + o) * pw(cos(a), E1), (B + o) * pw(sin(a), E1), z)) for a in [2 * pi * (k + .5) / n for k in range(n)]]

# ---- skeleton -------------------------------------------------------------------------------------------------------------------
HUB = V((0, 0, .380))
LEGS = {}
for n, x, y, deg in (("fr", .245, .165, 42), ("mr", .285, 0, 0), ("br", .245, -.165, -45)):
    for side, s in (("r", 1), ("l", -1)):
        o = V((s * cos(radians(deg)), sin(radians(deg)), 0))
        h = V((s * x, y, .262))
        LEGS[n[0] + side] = (o, h, h + o * .225 + Z * .125, h + o * .290 - Z * .262)
ARM = {"r": (V((.23, .20, .285)), V((.50, .33, .38)), V((.34, .50, .33))), "l": (V((-.23, .20, .285)), V((-.53, .30, .38)), V((-.42, .48, .32)))}
WR, WL = ARM["r"][2], ARM["l"][2]
PRESS, HOOK, THUMB = WR + Y * .345, WL + V((.200, .465, 0)), WL + V((.045, .040, 0))
EYE = {"r": (V((.120, .322, .405)), V((.152, .368, .682))), "l": (V((-.120, .322, .405)), V((-.152, .368, .682)))}

data = bpy.data.armatures.new("Armature")
rig = bpy.data.objects.new("Armature", data)
bpy.context.scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode="EDIT")
def bone(name, head, tail, parent=None):
    b = data.edit_bones.new(name)
    b.head, b.tail = head, tail
    if parent:
        b.parent = data.edit_bones[parent]
bone("root", V((0, 0, 0)), V((0, 0, .2)))
bone("body", HUB, HUB + Z * .15, "root")
bone("shell", V((0, 0, Z0)), V((0, 0, Z0 + H)), "body")
for s in "rl":
    bone(f"eye_{s}", *EYE[s], "body")
    bone(f"lid_{s}", EYE[s][1], EYE[s][1] + Z * .05, f"eye_{s}")
    bone(f"arm_{s}_a", ARM[s][0], ARM[s][1], "body")
    bone(f"arm_{s}_b", ARM[s][1], ARM[s][2], f"arm_{s}_a")
    bone(f"claw_{s}", ARM[s][2], ARM[s][2] + Y * .2, f"arm_{s}_b")
bone("stamp", WR + Y * .22, WR + Y * .33, "claw_r")
bone("press", PRESS, PRESS + Y * .1, "stamp")
bone("thumb", THUMB, THUMB + V((.08, .2, 0)), "claw_l")
bone("pincer", HOOK, HOOK + Y * .1, "claw_l")
for n, (o, h, k, s) in LEGS.items():
    bone(f"leg_{n}_a", h, k, "body")
    bone(f"leg_{n}_b", k, s, f"leg_{n}_a")
bpy.ops.object.mode_set(mode="OBJECT")
know(rig)
body, shell_ = only("body"), only("shell")

# ---- small makers -----------------------------------------------------------------------------------------------------------------
def lathe(c, axis, profile, tint, weight, n=12, caps=(True, True), spin=0., **kw):
    """Rings of (distance along the axis, radius); the profile carries its own chamfers."""
    c, d = V(c), V(axis).normalized()
    u = d.cross(Z if abs(d.z) < .9 else Y).normalized()
    w = d.cross(u)
    return rings([[c + d * h + (u * cos(a) + w * sin(a)) * r for a in [spin + 2 * pi * k / n for k in range(n)]] for h, r in profile], tint, weight, caps=caps, **{**kw, "bevel": 0})

def ball(c, r, tint, weight, n=8, **kw):
    lathe(c, Z, [(sin(radians(t)) * r, cos(radians(t)) * r) for t in (-64, -24, 24, 64)], tint, weight, n, **{"tone": (.70, 1.08), **kw})

def hinge(c, axis, r, half, weight, tint=BRASS):
    """A brass drum joint with a bright pin showing at both ends."""
    d = V(axis).normalized()
    lathe(c, d, ((-half, r * .80), (-half * .72, r), (half * .72, r), (half, r * .80)), worn(tint, 19), weight, 10, **metal)
    for s in (-1, 1):
        stud(V(c) + d * s * half, d * s, r * .42, BRIGHT, weight)

def spread_over(a, b, n):
    return [a + (b - a) * k / n for k in range(n + 1)]

def plate(th0, th1, ph0, ph1, nt, np_, out, thick, tint, weight=shell_, **kw):
    sheet([[dome(th, ph, out) for ph in spread_over(ph0, ph1, np_)] for th in spread_over(th0, th1, nt)], tint, weight, thick, False, **kw)

# ---- shell: navy plates between brass straps, a cream band down the middle with the bell on top ---------------------------------------
hull([dome(th, ph, -.045)[0] for th in range(-80, 81, 20) for ph in range(-90, 91, 20)], DARK * .8, body, bevel=0)
STRAP = (17, 26)
for s in (-1, 1):
    for i, (a, b) in enumerate(((-87, -33), (-29, 29), (33, 87))):
        shade = NAVY * (1.12, 1.0, 1.08)[i]
        plate(s * (STRAP[1] - 1), s * 82, a, b, 4, 4, .004, .034, lambda p, c=shade: c * (.92 + .34 * noise.noise(p * 9) + .35 * ramp(p.z, Z0, Z0 + H)), **enamel)
    plate(s * STRAP[0], s * STRAP[1], -87, 87, 1, 12, .020, .045, worn(BRASS), **metal)
    for ph in (-31, 31):
        plate(s * (STRAP[1] - 2), s * 80, ph - 4.5, ph + 4.5, 4, 1, .017, .040, BRASS * .94, **plain)
        for th in (38, 54):
            p, n = dome(s * th, ph, .016)
            stud(p, n, .0115, BRIGHT, shell_)
    for ph in (-72, -48, -16, 16, 48, 72):
        p, n = dome(s * sum(STRAP) / 2, ph, .019)
        stud(p, n, .0125, BRIGHT, shell_)
for s in (-1, 1):
    # A boss at each side, where the straps meet.
    lathe((s * (A - .040), 0, Z0 + .045), (s, 0, .35), ((0, .062), (.040, .058), (.050, .040)), worn(BRASS), shell_, 9)
plate(-STRAP[0] - 1, STRAP[0] + 1, -87, 87, 4, 10, .006, .036, lambda p: CREAM * (.96 + .12 * noise.noise(p * 7)), bevel=0, tone=(.80, 1.04), jitter=.03)
def flat(points, low, high, tint, centre=.01, **kw):
    """A flat convex piece laid on the crown of the shell."""
    hull([V((x, y + centre, crown(x, y + centre) + h)) for x, y in points for h in (low, high)], tint, shell_, **kw)
circle = lambda r, n=16, x=0, y=0: [(x + cos(2 * pi * (k + .5) / n) * r, y + sin(2 * pi * (k + .5) / n) * r) for k in range(n)]
flat(circle(.120), 0, .020, BRASS, **metal)
flat(circle(.101), .010, .024, NAVY * 1.05, bevel=0, tone=(.85, 1.12))
bell = dict(bevel=.003, tone=(.86, 1.05), edge=.10, jitter=.02)
flat([(sx * x, y) for x, y in ((.016, -.060), (.032, -.046), (.038, -.022), (.046, .016)) for sx in (-1, 1)], .020, .038, BRIGHT, **bell)
flat([(sx * x, y) for x, y in ((.044, .012), (.066, .036), (.066, .048)) for sx in (-1, 1)], .020, .042, BRIGHT, **bell)
flat(circle(.015, 6, 0, .058), .020, .036, BRIGHT * .92, bevel=0)
flat(circle(.012, 6, 0, -.068), .020, .036, BRIGHT * .92, bevel=0)

# ---- rim, tub and belly -------------------------------------------------------------------------------------------------------------
rings([outline(o, z) for o, z in ((-.02, .350), (.032, .350), (.044, .364), (.044, .398), (.030, .414), (-.02, .414))], worn(BRASS), body, closed=True, **metal)
for k in range(14):
    a = 2 * pi * (k + .5) / 14
    p = V(((A + .043) * pw(cos(a), E1), (B + .043) * pw(sin(a), E1), .381))
    stud(p, (pw(cos(a), 2 - E1) / A, pw(sin(a), 2 - E1) / B, 0), .015, BRIGHT, body)
rings([outline(o, z, 18) for o, z in ((-.150, .222), (-.075, .242), (-.030, .290), (-.012, .356))], lambda p: DARK * (1.25 + .4 * noise.noise(p * 8)), body, bevel=0, tone=(.80, 1.15))
for sx in (-1, 1):
    # Two wooden runners under the tub, like the feet of a chest.
    hull([V((sx * x, y, z)) for x in (.120, .165) for y, z in ((-.21, .250), (.21, .250), (-.17, .204), (.17, .204))], grain, body, bevel=.006, tone=(.66, 1.12))
lathe((0, 0, .226), -Z, ((0, .128), (.010, .128), (.015, .118)), CREAM, body, 14, tone=(.80, 1.02))
lathe((0, 0, .216), -Z, ((0, .030), (.006, .046), (.026, .052), (.040, .064), (.048, .080), (.056, .080)), BRIGHT, body, 12, **bell)
ball((0, 0, .158), .016, BRONZE, body, 6)
for s in (-1, 1):
    # Corner irons, front and back.
    for q in (-1, 1):
        a = radians(45)
        out = V((s * .72, q * .70, 0))
        c = V((s * (A + .036) * pw(cos(a), E1), q * (B + .036) * pw(sin(a), E1), .382))
        t = V((-out.y, out.x, 0)).normalized()
        hull([c + out.normalized() * d + t * w + Z * z for d, w, z in ((.022, .040, -.044), (.022, .040, .030), (-.030, .052, .046), (-.03, .058, -.044), (.004, .046, .050)) for w in (-w, w)], BRASS * 1.02, body, **plain)
        stud(c + out.normalized() * .022, out, .016, BRIGHT, body)
# The lock on the front, and the customs seal on the back.
lock = B + .040
hull([V((sx * x, lock + y, z)) for x, z in ((.050, .432), (.056, .392), (.040, .345), (.018, .326)) for sx in (-1, 1) for y in (0, .020)], BRIGHT * .96, body, **metal)
hull([V((cos(a) * .013, lock + y, .394 + sin(a) * .013)) for a in [pi * k / 4 for k in range(8)] for y in (.01, .026)], DARK * .5, body, bevel=0)
hull([V((sx * x, lock + y, z)) for x, z in ((.005, .392), (.011, .356)) for sx in (-1, 1) for y in (.01, .026)], DARK * .5, body, bevel=0)
hull([V((sx * x, -lock - y, z)) for x, z in ((.052, .440), (.052, .356), (.030, .330)) for sx in (-1, 1) for y in (0, .016)], BRASS, body, **metal)
lathe((0, -lock - .012, .392), -Y, ((0, .038), (.012, .036), (.016, .028)), CREAM, body, 10, bevel=.003)

# ---- eyes: a glowing ball in a brass cup; a visor, like the big machine's, turns over it to close -------------------------------------
def bowl(c, pole, r, thick, cover, tint, weight, n=9):
    turns = [cover * t for t in (.18, .60, 1.)]
    lathe(c, pole, [(cos(radians(t)) * q, sin(radians(t)) * q) for t, q in [(t, r) for t in turns] + [(t, r - thick) for t in turns[::-1]]], tint, weight, n, bevel=0, tone=(.70, 1.08), edge=0)
R_EYE = .052
for s in "rl":
    b, e = EYE[s]
    eye, d = only(f"eye_{s}"), (e - b).normalized()
    lathe(b - d * .01, d, ((0, .034), (.022, .034), (.040, .022)), BRASS, body, 8, **metal)
    tube([b, b + d * .09, b + d * .17, e], (.0175, .0165, .0165, .020), DARK * 1.25, eye, n=7, bevel=0)
    for t in (.085, .135, .185):
        lathe(b + d * t, d, ((-.007, .020), (-.004, .025), (.004, .025), (.007, .020)), BRASS, eye, 8, bevel=0)
    ball(e, R_EYE, GLOW, eye, 9, mat="glow")
    bowl(e, V((0, -.80, -.60)), R_EYE * 1.12, .006, 80, DARK * 1.1, eye)
    bowl(e, V((0, -cos(radians(4)), sin(radians(4)))), R_EYE * 1.27, .008, 90, NAVY * 1.15, only(f"lid_{s}"))
    for sx in (-1, 1):
        stud(e + X * sx * R_EYE * 1.22, X * sx, .014, BRIGHT, only(f"lid_{s}"))

# ---- legs -----------------------------------------------------------------------------------------------------------------------------
for n, (o, h, k, s) in LEGS.items():
    a, b, side = only(f"leg_{n}_a"), only(f"leg_{n}_b"), V((-o.y, o.x, 0))
    ball(h, .046, BRASS * .95, body)
    d = (k - h).normalized()
    tube([h, h.lerp(k, .30), h.lerp(k, .7), k], (.028, .034, .036, .032), grain, a, n=7, flat=.92, rough=.05, bevel=.005, tone=(.66, 1.12))
    band(h.lerp(k, .66), d, .026, .043, .015, BRASS, a, 8, .2, **plain)
    hinge(k, side, .044, .034, a)
    d = (s - k).normalized()
    bow = lambda t: k.lerp(s, t) + o * .022 * sin(pi * t)
    tube([bow(t) for t in (0, .22, .46, .70)], (.031, .036, .031, .024), grain, b, n=7, rough=.05, bevel=0, tone=(.66, 1.12))
    band(bow(.60), d, .020, .034, .012, BRASS, b, 8, .2, **plain)
    e = (s - bow(.68)).normalized()
    u, w = e.cross(side).normalized(), side
    hull([bow(.68) + (u * cos(t) + w * sin(t)) * .029 for t in [2 * pi * q / 7 for q in range(7)]] + [bow(.80) + (u * cos(t) + w * sin(t)) * .023 for t in [2 * pi * q / 7 for q in range(7)]] + [s + Z * .012 + side * q * .006 for q in (-1, 1)] + [s],
         BRONZE * 1.1, b, bevel=0, tone=(.70, 1.12))

# ---- arms -----------------------------------------------------------------------------------------------------------------------------
for q in "rl":
    h, k, s = ARM[q]
    a, b = only(f"arm_{q}_a"), only(f"arm_{q}_b")
    ball(h, .054, BRASS * .95, body)
    d, e = (k - h).normalized(), (s - k).normalized()
    side = d.cross(e).normalized()
    tube([h, h.lerp(k, .3), h.lerp(k, .7), k], (.032, .040, .044, .038), grain, a, n=8, rough=.05, bevel=0, tone=(.66, 1.12))
    band(h.lerp(k, .62), d, .030, .052, .020, BRASS, a, 9, .2, **plain)
    hinge(k, side, .056, .050, a)
    tube([k, k.lerp(s, .35), k.lerp(s, .75), s], (.036, .044, .046, .038), grain, b, n=8, rough=.05, bevel=0, tone=(.66, 1.12))
    lathe(k.lerp(s, .30), e, ((0, .050), (.012, .058), (.075, .062), (.088, .054)), NAVY if q == "l" else BRONZE, b, 9, **(enamel if q == "l" else metal))

# ---- right claw: the seal press -------------------------------------------------------------------------------------------------------
claw, stamp = only("claw_r"), only("stamp")
ball(WR, .056, BRONZE, claw)
lathe(WR, Y, ((.020, .060), (.050, .098), (.060, .108), (.195, .108), (.212, .094), (.214, .058)), worn(BRASS, 17), claw, 10, spin=.31, **metal)
for y in (.074, .186):
    lathe(WR, Y, ((y - .017, .104), (y - .012, .119), (y + .012, .119), (y + .017, .104)), BRIGHT * .92, claw, 10, spin=.31, **metal)
hull([WR + V((sx * x, y, z)) for x, z in ((.040, .104), (.034, .120)) for y in (.094, .166) for sx in (-1, 1)], NAVY * 1.1, claw, **enamel)
# Its lever, laid back over the wrist.
tube([WR + V((0, .130, .110)), WR + V((0, .105, .150)), WR + V((0, .030, .182)), WR + V((0, -.050, .190))], (.020, .018, .016, .015), BRONZE, claw, n=6, bevel=0)
ball(WR + V((0, -.062, .190)), .027, BRIGHT, claw)
lathe(WR, Y, ((.055, .044), (.270, .044)), BRIGHT * .82, stamp, 10, bevel=0, tone=(.70, 1.06))
lathe(WR, Y, ((.240, .062), (.262, .066), (.272, .118), (.284, .132), (.318, .132), (.330, .120)), worn(BRASS, 17), stamp, 14, **metal)
lathe(WR, Y, ((.325, .108), (.338, .104)), BRONZE * 1.1, stamp, 14, bevel=.003)
for pts, tint in (([(.018, .058), (.034, .046), (.044, -.014)], BRIGHT), ([(.042, -.010), (.064, -.034), (.064, -.046)], BRIGHT)):
    hull([WR + V((sx * x, y, z)) for x, z in pts for sx in (-1, 1) for y in (.332, .345)], tint, stamp, bevel=.002)
hull([WR + V((cos(t) * .013, y, -.056 + sin(t) * .013)) for t in [pi * k / 3 for k in range(6)] for y in (.332, .343)], BRIGHT, stamp, bevel=0)

# ---- left claw: the long hook ---------------------------------------------------------------------------------------------------------
def blade(stations, sharp, thick, weight, plates):
    """A flat blade along (x, y, half width) from the wrist; sharp is the side of the cutting edge, 1 for right."""
    c = [WL + V((x, y, 0)) for x, y, _ in stations]
    r = []
    for i in range(len(c)):
        t = (c[min(i + 1, len(c) - 1)] - c[max(i - 1, 0)]).normalized()
        r.append(V((t.y, -t.x, 0)) * sharp)
    w = [q for *_, q in stations]
    deep = [thick * min(1, .25 + q / .045) for q in w]
    at = lambda i, u, z: c[i] + r[i] * u * w[i] + Z * z * deep[i]
    def tint(p):
        i = min(range(len(c)), key=lambda j: (c[j] - p).length)
        t = max(0, min(1, ramp((p - c[i]).dot(r[i]) / max(w[i], .012), .25, .85)))
        return BRASS * (.94 * (1 - t)) + BRIGHT * (1.05 * t)
    rings([[at(i, u, z) for u, z in ((-1, -.4), (-1, .4), (-.5, 1), (.3, .8), (1, 0), (.3, -.8), (-.5, -1))] for i in range(len(c))], tint, weight, bevel=.003, tone=(.74, 1.05), edge=.10)
    for z in (-1, 1):
        for i, j in plates:
            hull([at(m, u, z * q) for m, u0, u1 in ((i, -.86, .20), (j, -.86, .20)) for u, q in ((u0, .5), (u0 + .12, 1.45), (u1 - .10, 1.40), (u1, .7))], NAVY * random.uniform(1.0, 1.18), weight, **enamel)
            if z > 0:
                stud(at(i, -.32, 1.42).lerp(at(j, -.32, 1.42), .5), Z, .011, BRIGHT, weight)
claw = only("claw_l")
blade([(.000, .015, .038), (-.042, .085, .056), (-.074, .180, .064), (-.066, .290, .060), (-.012, .390, .050), (.070, .452, .036), (.150, .472, .018), (.200, .465, .003)], 1, .024, claw, ((1, 2), (2, 3), (3, 4)))
blade([(.035, .030, .032), (.082, .105, .040), (.114, .185, .032), (.122, .255, .018), (.112, .292, .003)], -1, .022, only("thumb"), ((0, 1),))
hinge(WL, Z, .062, .046, claw, BRASS)
hinge(THUMB, Z, .034, .040, only("thumb"), BRONZE)

# ---- poses ----------------------------------------------------------------------------------------------------------------------------
# A pose is a handful of numbers; every frame is baked. Angles in degrees, right and clockwise-from-above positive.
REST = {b.name: b.matrix_local.copy() for b in data.bones}
PARENT = {b.name: b.parent.name if b.parent else None for b in data.bones}
BASE = dict(x=0., y=0., z=0., pitch=0., roll=0., yaw=0., floor=0.,     # the body; pitch is nose up, floor=1 lies on whatever is lowest
            lift=0., gape=0., rattle=0.,                              # the shell in its rim: up, tipped back, tipped right
            eye_p=0., eye_s=0., eye_r=0., eye_l=0., lid=0.,          # stalks forward, right, each alone; lids 0 open to 1 shut
            ra=48., rr=.56, rz=.33, ryaw=-20., rpitch=0., rroll=0., ram=0., stuck=0.,   # right hand round the body: angle, distance, height
            la=-52., lr=.56, lz=.32, lyaw=30., lpitch=0., lroll=0., grip=0.,           # left hand, and how far the thumb opens
            spread=0., **{k + n: 0. for n in LEGS for k in ("up_", "fwd_", "out_", "air_", "fold_")})  # feet; air=1 goes with the body
move = lambda v: Matrix.Translation(v)
def turn(c, deg, axis):
    return move(c) @ Matrix.Rotation(radians(deg), 4, axis) @ move(-V(c))
LOW = [dome(th, ph, .012)[0] for th in range(-75, 76, 15) for ph in range(-90, 91, 15)] + outline(.044, .381, 24) + [V((x, y + .01, crown(x, y + .01) + .040)) for x, y in circle(.055, 8)]
# Points that must stay above the ground when it tumbles: the press's rim and lever, the hook's edge.
KEEP = {"r": [WR + V((cos(t) * r, y, sin(t) * r)) for y, r in ((.332, .134), (.284, .134), (.08, .120)) for t in [pi * k / 5 for k in range(10)]] + [WR + V((0, -.062, .222))],
        "l": [WL + V((x, y, z)) for x, y in ((-.14, .18), (-.12, .30), (-.05, .43), (.05, .49), (.200, .465), (.112, .292), (0, 0)) for z in (-.055, .055)]}
class Chain:
    """Two bones from h over k to s, bending in the plane given by a pole."""
    def __init__(self, h, k, s, pole):
        self.h, self.k, self.s, self.pole, self.a, self.b = h, k, s, V(pole), (k - h).length, (s - k).length
        e = (s - h).normalized()
        self.n = -e.cross((k - h) - e * (k - h).dot(e)).normalized()
    def solve(self, goal):
        to = goal - self.h
        gap = max(abs(self.a - self.b) * 1.02, min(to.length, (self.a + self.b) * .999))
        e = to.normalized()
        pole = (self.pole - e * self.pole.dot(e)).normalized()
        along = (self.a ** 2 - self.b ** 2 + gap * gap) / (2 * gap)
        k = self.h + e * along + pole * math.sqrt(max(0, self.a ** 2 - along * along))
        s = self.h + e * gap
        n = -e.cross(pole).normalized()
        frame = lambda d, n: Matrix((d, n, d.cross(n))).transposed()
        swing = lambda d0, d1, at0, at1: move(at1) @ (frame(d1.normalized(), n) @ frame(d0.normalized(), self.n).transposed()).to_4x4() @ move(-at0)
        return swing(self.k - self.h, k - self.h, self.h, self.h), swing(self.s - self.k, s - k, self.k, k), k, s
CHAINS = {n: Chain(h, k, s, o * .8 + Z) for n, (o, h, k, s) in LEGS.items()}
CHAINS.update(R=Chain(*ARM["r"], (1, -.35, .55)), L=Chain(*ARM["l"], (-1, -.35, .55)))
FAULTS = {}
def fault(kind, size):
    FAULTS[kind] = max(FAULTS.get(kind, 0), size)

def solve(p, held=None):
    d = {"root": Matrix()}
    spin = turn(HUB, -p["yaw"], "Z") @ turn(HUB, p["pitch"], "X") @ turn(HUB, p["roll"], "Y")
    down = -min((spin @ v).z for v in LOW) if p["floor"] else 0
    d["body"] = P = move(V((p["x"], p["y"], p["z"] + p["floor"] * down))) @ spin
    back = P.inverted()
    d["shell"] = P @ move(Z * p["lift"]) @ turn((0, -B, Z0), p["gape"], "X") @ turn((0, 0, Z0), p["rattle"], "Y")
    for s in "rl":
        d[f"eye_{s}"] = P @ turn(EYE[s][0], -(p["eye_p"] + p["eye_" + s]), "X") @ turn(EYE[s][0], p["eye_s"], "Y")
        d[f"lid_{s}"] = d[f"eye_{s}"] @ turn(EYE[s][1], -168 * p["lid"], "X")
    for q, name in (("r", "R"), ("l", "L")):
        t = radians(p[q + "a"])
        W = ARM[q][2]
        hand = move(V((sin(t) * p[q + "r"], cos(t) * p[q + "r"], p[q + "z"]))) @ Matrix.Rotation(radians(-p[q + "yaw"]), 4, "Z") @ Matrix.Rotation(radians(p[q + "pitch"]), 4, "X") @ Matrix.Rotation(radians(p[q + "roll"]), 4, "Y")
        if q == "r" and p["stuck"] and held:
            # The press stays where it hit while the body pulls.
            hand = hand.lerp(back @ held @ move(W), p["stuck"])
        low = min((P @ hand @ (v - W + (Y * p["ram"] if q == "r" and v.y > WR.y + .2 else V()))).z for v in KEEP[q])
        if low < 0:
            hand.translation -= back.to_3x3() @ Z * low
        goal = hand.translation.copy()
        a, b, _, wrist = CHAINS[name].solve(goal)
        fault("hand short of its goal " + q, (wrist - goal).length)
        hand.translation = wrist
        d[f"arm_{q}_a"], d[f"arm_{q}_b"], d[f"claw_{q}"] = P @ a, P @ b, P @ hand @ move(-W)
    d["stamp"] = d["press"] = d["claw_r"] @ move(Y * p["ram"])
    d["thumb"], d["pincer"] = d["claw_l"] @ turn(THUMB, -p["grip"], "Z"), d["claw_l"]
    for n, (o, h, k, s) in LEGS.items():
        shift = o * (p["spread"] * (1 - p["air_" + n]) + p["out_" + n]) + V((0, p["fwd_" + n], p["up_" + n]))
        curled = V((h.x * .42, h.y * .75, .085))
        goal = (back @ (s + shift)).lerp(s.lerp(curled, p["fold_" + n]) + shift, p["air_" + n])
        goal = back @ V((*(P @ goal).xy, max(0, (P @ goal).z)))
        a, b, knee, foot = CHAINS[n].solve(goal)
        if p["air_" + n] == 0:
            fault("foot off its mark", (foot - goal).length)
        for t in (.2, .3, .4, .5, .6, .7, .8, .9, 1.):
            v = h.lerp(knee, t)
            if abs(v.x / (A + .044)) ** (2 / E1) + abs(v.y / (B + .044)) ** (2 / E1) < 1:
                fault("leg into the rim", v.z + .034 - .350)
        d[f"leg_{n}_a"], d[f"leg_{n}_b"] = P @ a, P @ b
    return d

EASE = {"inout": lambda t: t * t * (3 - 2 * t), "in": lambda t: t ** 2.4, "out": lambda t: 1 - (1 - t) ** 3,
        "spring": lambda t: 1 - math.exp(-5.5 * t) * cos(t * 9.5), "line": lambda t: t}

def clip(name, *keys, also=None):
    """keys: (frame, how it arrives, changes); values carry over. also(frame) adds small motions on top."""
    poses, now = [], dict(BASE)
    for f, how, changes in keys:
        assert set(changes) <= set(BASE), changes
        now = {**now, **changes}
        poses.append((f, how, now))
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    rig.animation_data_create()
    rig.animation_data.action = act
    held = solve({**poses[0][2], "stuck": 0.})["claw_r"]
    FAULTS.clear()
    for f in range(poses[-1][0] + 1):
        for (f0, _, a), (f1, how, b) in zip(poses, poses[1:]):
            if f <= f1:
                t = 1 if f == f1 else EASE[how]((f - f0) / (f1 - f0))
                p = {k: a[k] + (b[k] - a[k]) * t for k in a}
                break
        for k, v in (also(f) if also else {}).items():
            p[k] += v
        d = solve(p, held)
        for bone_ in rig.pose.bones:
            up = PARENT[bone_.name]
            r = REST[bone_.name]
            bone_.rotation_mode = "QUATERNION"
            bone_.matrix_basis = r.inverted() @ ((d[up].inverted() if up else Matrix()) @ d[bone_.name]) @ r
            for channel in ("location", "rotation_quaternion"):
                bone_.keyframe_insert(channel, frame=f + 1)
    curves = {}
    for c in act.fcurves:
        for k in c.keyframe_points:
            k.interpolation = "LINEAR"
        if c.data_path.endswith("rotation_quaternion"):
            curves.setdefault(c.data_path, []).append(c)
    for four in curves.values():
        for i in range(1, len(four[0].keyframe_points)):
            if sum(c.keyframe_points[i].co.y * c.keyframe_points[i - 1].co.y for c in four) < 0:
                for c in four:
                    c.keyframe_points[i].co.y *= -1
    print("CLIP", name, f"{poses[-1][0] / 30:.3f} s", {k: round(v, 3) for k, v in FAULTS.items() if v > .004})
    return act

every = lambda k, v, legs=LEGS: {k + n: v for n in legs}
TRIPOD = ("fr", "ml", "br")
RIGHT_LEGS, LEFT_LEGS, FRONT, MID, HIND = ("fr", "mr", "br"), ("fl", "ml", "bl"), ("fr", "fl"), ("mr", "ml"), ("br", "bl")

# Move: at 3.3 m/s the ground passes .11 m a frame. Each foot stands for 3 frames (.33 m) and swings for 5, so a loop of 8 frames covers .88 m.
SPEED, LOOP, STAND = 3.3, 8, 3
def scuttle(f):
    out, step = {}, SPEED / 30
    for n in LEGS:
        t = (f + (0 if n in TRIPOD else LOOP / 2)) % LOOP
        u = max(0, (t - STAND) / (LOOP - STAND))
        out["fwd_" + n] = step * STAND / 2 - step * t if t <= STAND else step * STAND * (EASE["inout"](u) - .5)
        out["up_" + n] = .085 * sin(pi * u)
    a = 2 * pi * f / LOOP
    return {**out, "z": .011 * cos(2 * (a - radians(157.5))), "roll": 2.6 * sin(a), "yaw": 2.2 * cos(a), "pitch": 1.2 * sin(2 * a), "rz": .014 * cos(2 * a), "lz": .014 * cos(2 * a - .5),
            "ryaw": 3 * sin(a - .6), "lyaw": 4 * sin(a - .9), "eye_p": 5 * cos(2 * a - 1.2), "eye_s": -3 * sin(a - .8), "lift": .004 + .004 * cos(2 * a - .8)}

def fidget(f):
    """One foot taps twice; the eyes look about, never together."""
    tap = lambda a: max(0, sin(pi * (f - a) / 5)) if a <= f <= a + 5 else 0
    flick = lambda a, n: sin(pi * (f - a) / n) ** 2 if a <= f <= a + n else 0
    return {"up_fl": .055 * (tap(20) + tap(27)), "fwd_fl": .025 * (tap(20) + tap(27)), "eye_l": 13 * flick(8, 7) - 7 * flick(33, 8), "eye_r": -9 * flick(11, 9) + 12 * flick(36, 6),
            "grip": 16 * flick(14, 5) + 12 * flick(21, 5), "ram": .022 * flick(33, 5), "lid": .55 * flick(41, 5)}

def paddle(f, size=1.):
    """Legs of a crab on its back: rowing in pairs, a third of a turn apart."""
    out = {}
    for i, n in enumerate(LEGS):
        a = 2 * pi * (f / 15 + (i // 2) / 3 + (.5 if n[1] == "l" else 0))
        out["fwd_" + n], out["up_" + n] = .125 * sin(a) * size, .080 * cos(a) * size
    a = 2 * pi * f / 30
    return {**out, "roll": 7 * sin(a) * size, "pitch": 3 * sin(2 * a + 1) * size, "eye_r": 8 * sin(2 * a) * size, "eye_l": -8 * sin(2 * a + .7) * size, "grip": (14 + 14 * sin(2 * a)) * size, "ra": 5 * sin(a) * size, "la": 5 * cos(a) * size}

WOUND = dict(pitch=30., y=-.125, z=.065, roll=6., yaw=10., ra=106., rr=.46, rz=.66, ryaw=-6., rpitch=-8., ram=-.030, la=-36., lr=.54, lz=.36, lyaw=48., grip=22., eye_p=-24., lid=.30, lift=.006,
             **every("air_", 1., FRONT), **every("fold_", .22, FRONT), **every("up_", .03, FRONT))
STRUCK = dict(pitch=-5., y=.150, z=-.080, roll=0., yaw=-8., ra=13., rr=.690, rz=.425, ryaw=2., rpitch=5., ram=.140, la=-78., lr=.52, lz=.33, lyaw=-10., grip=5., eye_p=16., lid=.18, lift=0., spread=.020,
              **every("air_", 0., FRONT), **every("fold_", 0., FRONT), **every("up_", 0.), **every("fwd_", .165, FRONT), **every("out_", .055, FRONT))
DRAWN = dict(yaw=-34., z=-.070, pitch=-4., roll=-7., x=-.030, la=-98., lr=.655, lz=.400, lyaw=-70., lroll=0., grip=38., ra=34., rr=.52, rz=.33, ryaw=-46., eye_s=16., eye_p=8., lid=.30, spread=.045)
SWUNG = dict(DRAWN, yaw=34., z=-.060, pitch=-3., roll=6., x=.030, la=6., lr=.655, lz=.385, lyaw=74., grip=6., ra=96., rr=.46, rz=.42, ryaw=12., eye_s=-12., eye_p=6., lid=.12)
RAISED = dict(pitch=58., y=-.235, z=.125, ra=104., rr=.50, rz=.52, ryaw=46., rpitch=12., ram=.050, la=-104., lr=.54, lz=.50, lyaw=-58., lpitch=10., grip=40., eye_p=-26., lid=0., lift=.014, gape=-2.,
              **every("air_", 1., FRONT + MID), **every("fold_", .18, FRONT + MID), **every("fwd_", .07, HIND))
FLIP = dict(floor=1., x=0., y=0., z=0., pitch=0., yaw=0., roll=180., ra=62., rr=.60, rz=.46, ryaw=30., rpitch=0., ram=0., la=-66., lr=.60, lz=.50, lyaw=-22., lpitch=0., grip=14., eye_p=62., eye_s=0., lid=.10, lift=0., gape=0., rattle=0.,
            spread=0., **every("air_", 1.), **every("fold_", .30), **every("up_", 0.), **every("fwd_", 0.), **every("out_", 0.))
def kicks(f):
    """Two kicks: the legs draw in, then shoot out almost together, the second time weaker."""
    out = {}
    for i, n in enumerate(LEGS):
        k = sin(2 * pi * (f - 20 - i % 3 * .5) / 7) * (1 if f < 27 else .7) if 20 + i % 3 * .5 <= f <= 34 + i % 3 * .5 else 0
        out["fold_" + n], out["up_" + n], out["out_" + n] = (.45 if k > 0 else .30) * k, .13 * min(0, k), -.10 * min(0, k)
    return {**out, "rattle": 2 * sin(2 * pi * (f - 20) / 7) if 20 <= f <= 34 else 0}

CLIPS = [
    # Breathes on its legs; the shell and the claws follow a beat late.
    clip("Idle", (0, "line", {}), (14, "inout", dict(z=-.014, lift=.003, rz=.340, lz=.326, rpitch=2., eye_p=-3.)), (26, "inout", dict(z=.006, lift=0., rz=.322, lz=.334, la=-54., ra=46., eye_p=3., eye_s=4.)),
         (38, "inout", dict(z=-.008, rz=.338, lz=.318, rpitch=-1., eye_s=-3.)), (48, "inout", dict(BASE)), also=fidget),
    clip("Move", *((f, "line", dict(z=-.018, pitch=-3., ra=44., rr=.55, rz=.345, la=-50., lr=.55, lz=.345, lyaw=34., eye_p=9.)) for f in (0, LOOP)), also=scuttle),
    # A dip, then up on the hind legs with the press drawn back over the shoulder, and it hangs there.
    clip("Windup", (0, "line", {}), (4, "out", dict(z=-.045, pitch=-6., y=.020, ra=40., rz=.30, ram=.02, eye_p=8.)),
         (13, "inout", dict({**WOUND, "pitch": 33., "y": -.135, "roll": 8.})), (18, "inout", WOUND)),
    # The ram fires as the body drops behind it.
    clip("Strike", (0, "line", WOUND), (1, "line", dict(pitch=14., y=-.02, z=.02, ra=66., rr=.55, rz=.60, ram=-.030, eye_p=-30., **every("fold_", .1, FRONT))),
         (3, "out", dict({**STRUCK, "y": .172, "z": -.088, "pitch": -7.})), (5, "inout", STRUCK)),
    # Stuck: two tugs with the whole body, then it pops free, sits back and gathers itself.
    clip("Recover", (0, "line", dict(STRUCK, stuck=1.)), (4, "out", dict(y=.112, z=-.098, pitch=4., roll=-4., eye_p=-10.)), (6, "inout", dict(y=.142, z=-.085, pitch=-4., roll=0., eye_p=8.)), (10, "out", dict(y=.100, z=-.066, pitch=9., roll=6., yaw=-3., eye_p=-18., lid=.5)),
         (13, "out", dict(stuck=0., y=-.055, z=.010, pitch=15., roll=-3., yaw=4., ra=52., rr=.50, rz=.50, ryaw=-8., rpitch=10., ram=.030, la=-62., lr=.55, lyaw=16., eye_p=10., lid=0., spread=0., **every("up_", .06, FRONT), **every("fwd_", .05, FRONT), **every("out_", .01, FRONT))),
         (18, "in", dict({**BASE, "z": -.034, "pitch": -4., "rz": .300, "lz": .295, "y": .010, "eye_p": 12.})), (24, "spring", dict(BASE))),
    # Turns away and sinks, hook drawn out behind its left side.
    clip("Cut_Windup", (0, "line", {}), (4, "out", dict(yaw=7., z=-.015, la=-44., lyaw=38., eye_s=-6.)), (16, "inout", dict({**DRAWN, "yaw": -37., "z": -.078, "la": -101., "lyaw": -76.})), (22, "inout", DRAWN)),
    # The body turns first and drags the hook round flat.
    clip("Cut", (0, "line", DRAWN), (1, "line", dict(yaw=-16., la=-90., lyaw=-72., roll=-5., ra=60., rz=.38, ryaw=-20.)), (3, "line", dict(yaw=16., la=-30., lr=.675, lz=.385, lyaw=-10., roll=1., x=0., ra=88., rr=.48, rz=.42, ryaw=6.)),
         (6, "out", SWUNG)),
    # Carried too far round, it totters on its right legs before it finds its feet.
    clip("Cut_Recover", (0, "line", SWUNG), (4, "out", dict(yaw=45., roll=13., x=.055, la=4., lyaw=86., z=-.045, eye_s=-20., up_ml=.075, up_bl=.045)), (10, "inout", dict(yaw=16., roll=-8., x=-.015, z=-.035, la=-22., lr=.60, lyaw=52., ra=66., rr=.54, rz=.36, eye_s=14., up_ml=0., up_bl=0., up_mr=.050)),
         (15, "inout", dict(yaw=-4., roll=4., x=.008, la=-48., lyaw=32., ra=50., ryaw=-16., eye_s=-6., up_mr=0.)), (21, "inout", dict(BASE))),
    # Knocked back on its legs, the lid jumping in its rim.
    clip("Stagger", (0, "line", {}), (2, "out", dict(y=-.105, z=-.020, pitch=15., roll=5., lift=.022, gape=-3.5, rattle=3., ra=66., rz=.44, ryaw=8., la=-72., lz=.44, lyaw=4., grip=30., eye_p=-34., lid=.6, **every("up_", .07, FRONT))),
         (6, "in", dict(y=-.030, z=-.045, pitch=-7., roll=-3., lift=0., gape=0., rattle=-1., rz=.29, ra=50., ryaw=-14., la=-55., lz=.29, lyaw=24., grip=6., eye_p=24., lid=.2, **every("up_", 0., FRONT))), (12, "spring", dict(BASE))),
    # Tipped up over its right legs; it teeters, then slams back down.
    clip("Stagger_Heavy", (0, "line", {}), (3, "out", dict(roll=46., x=.020, y=-.060, z=.100, pitch=6., lift=.020, rattle=4., gape=-3., ra=60., rr=.56, rz=.60, ryaw=10., la=-84., lr=.54, lz=.46, lyaw=-40., grip=36., eye_p=-14., eye_s=-26., lid=.5, **every("air_", 1., LEFT_LEGS), **every("fold_", .12, LEFT_LEGS))),
         (8, "inout", dict(roll=53., x=.035, z=.115, eye_s=16., lid=.1, fwd_ml=.05, fwd_fl=-.04, up_ml=.06, **every("fold_", .3, LEFT_LEGS))),
         (12, "in", dict(roll=-7., x=-.015, y=-.02, z=-.060, pitch=-3., lift=.018, rattle=-3., gape=-1.5, ra=48., rr=.56, rz=.29, ryaw=-16., la=-54., lr=.57, lz=.28, lyaw=22., grip=8., eye_s=-18., eye_p=12., lid=.5, fwd_ml=0., fwd_fl=0., up_ml=0., **every("air_", 0., LEFT_LEGS), **every("fold_", 0., LEFT_LEGS))), (18, "spring", dict(BASE))),
    # Thrown up on its hind legs, belly bare, rocking for balance with the other legs clutching at nothing.
    clip("Parried", (0, "line", {}), (3, "out", RAISED), (9, "inout", dict(pitch=68., y=-.265, z=.140, roll=-6., lift=.004, gape=0., eye_p=-10., eye_s=14., ra=96., la=-112.)), (15, "inout", dict(pitch=55., y=-.225, z=.115, roll=6., eye_p=-28., eye_s=-14., ra=108., la=-98.)),
         (19, "inout", dict(pitch=60., roll=2., y=-.235, eye_s=0.)), (24, "in", dict({**BASE, "pitch": -9., "z": -.070, "y": -.020, "lift": .014, "rz": .29, "lz": .28, "eye_p": 26., "lid": .35})), (30, "spring", dict(BASE)),
         also=lambda f: {k: v * max(0, min(1, f / 4, (23 - f) / 4)) for n, i in zip(FRONT + MID, range(4)) for k, v in (("fwd_" + n, .07 * sin(f * 1.05 + i * 1.7)), ("up_" + n, .07 * cos(f * 1.05 + i * 1.7)))}),
    # Bowled over onto its shell: a bounce, two kicks, and it folds up as the visors shut.
    clip("Death", (0, "line", {}), (3, "out", dict(z=.120, y=-.04, pitch=14., roll=24., lid=.5, lift=.02, rattle=4., eye_p=-20., ra=70., rz=.42, la=-74., lz=.42, lyaw=0., **every("air_", 1.), **every("fold_", .15))),
         (8, "line", dict(z=.330, y=-.03, pitch=5., roll=104., lift=.01, eye_p=20., rr=.52, lr=.50, rz=.44, lz=.44, **every("fold_", .55))), (13, "in", dict(FLIP, lid=.3)), (16, "out", dict(z=.050, roll=189., rattle=-3., pitch=3., **every("fold_", .15))), (19, "in", dict(FLIP, roll=177.)),
         (33, "line", dict(roll=180., eye_p=58., lid=.35)), (39, "inout", dict(lid=1., grip=2., eye_p=70., ra=70., rr=.575, rz=.505, ryaw=48., la=-74., lz=.535, lyaw=2., **every("fold_", 1.))), (42, "line", {}), also=kicks),
    # Thrown over from standing: it lands on its shell, bounces once and is already rowing when Flipped takes over.
    clip("Tip", (0, "line", {}), (2, "out", dict(z=.110, y=-.03, pitch=10., roll=34., lid=.4, lift=.02, rattle=4., eye_p=-18., ra=66., rz=.42, la=-70., lz=.42, lyaw=5., **every("air_", 1.), **every("fold_", .15))),
         (5, "line", dict(z=.300, y=-.02, pitch=4., roll=118., lift=.01, eye_p=24., rr=.53, lr=.52, rz=.45, lz=.46, **every("fold_", .55))), (8, "in", dict(FLIP, lid=.3)), (10, "out", dict(z=.042, roll=187., rattle=-3., pitch=2., **every("fold_", .15))), (12, "in", FLIP),
         also=lambda f: paddle(f - 12, max(0, (f - 7) / 5))),
    clip("Flipped", (0, "line", FLIP), (30, "line", FLIP), also=paddle),
    # Rocks one way, throws its legs the other and rolls up onto its feet.
    clip("Right", (0, "line", FLIP), (3, "inout", dict(roll=152., eye_p=50., **every("fold_", .75))), (8, "in", dict(floor=.55, z=.150, roll=282., pitch=5., eye_p=20., ra=58., rr=.50, rz=.42, ryaw=0., la=-62., lr=.48, lz=.42, lyaw=10., **every("fold_", .45))),
         (11, "out", dict(BASE, roll=367., z=-.060, pitch=-4., eye_p=20., lift=.012, rz=.30, lz=.29)), (15, "spring", dict(BASE, roll=360.)), also=lambda f: paddle(f, max(0, 1 - f / 3))),
]
crab, _ = finish(ROOT, "QuayCrab", rig, "QuayCrabBody", actions=CLIPS, strength=2.2)

# ---- checks -----------------------------------------------------------------------------------------------------------------------------
def look(clip_, frame):
    rig.animation_data.action = bpy.data.actions[clip_]
    bpy.context.scene.frame_set(frame + 1)
    return bpy.context.evaluated_depsgraph_get()
tip = lambda name: rig.pose.bones[name].head.copy()
polar = lambda v: (round(math.degrees(math.atan2(v.x, v.y)), 1), round(math.hypot(v.x, v.y), 3))
span = crab.data.vertices
print("SIZE x", [round(f(v.co.x for v in span), 3) for f in (min, max)], "y", [round(f(v.co.y for v in span), 3) for f in (min, max)], "z", [round(f(v.co.z for v in span), 3) for f in (min, max)])
print("BONES", {n: tuple(round(x, 3) for x in HEAD[n]) for n in ("root", "press", "pincer")})
ends = {}
for act in CLIPS:
    lowest = (9, 0, "")
    for f in range(int(act.frame_range[1])):
        ev = crab.evaluated_get(look(act.name, f))
        me = ev.to_mesh()
        co = [0.] * (len(me.vertices) * 3)
        me.vertices.foreach_get("co", co)
        i = min(range(len(me.vertices)), key=lambda j: co[3 * j + 2])
        lowest = min(lowest, (round(co[3 * i + 2], 3), f, crab.vertex_groups[span[i].groups[0].group].name))
        ev.to_mesh_clear()
        if f in (0, int(act.frame_range[1]) - 1):
            ends[act.name, f > 0] = {b.name: b.matrix.copy() for b in rig.pose.bones}
        if act.name == "Idle":
            for n in LEGS:
                off = (rig.pose.bones[f"leg_{n}_b"].tail - LEGS[n][3]).length
                assert off < .003 or (n == "fl" and 20 <= f <= 32), ("a foot leaves the ground in Idle", n, f, off)
        if act.name == "Move" and f:
            for n in LEGS:
                t = (f + (0 if n in TRIPOD else LOOP / 2)) % LOOP or LOOP
                if t <= STAND:
                    now = rig.pose.bones[f"leg_{n}_b"].tail.copy()
                    look("Move", f - 1)
                    gone = now - rig.pose.bones[f"leg_{n}_b"].tail
                    look("Move", f)
                    assert (gone + V((0, SPEED / 30, 0))).length < .002, ("a foot slides", n, f, gone)
    print("LOWEST", act.name, *lowest)
    assert lowest[0] > -.03, "it sinks into the ground"
for a, b in (("Idle", "Idle"), ("Move", "Move"), ("Flipped", "Flipped"), ("Windup", "Strike"), ("Strike", "Recover"), ("Cut_Windup", "Cut"), ("Cut", "Cut_Recover"), ("Flipped", "Right"), ("Idle", "Tip"), ("Tip", "Flipped"),
             *((n, "Idle") for n in ("Recover", "Cut_Recover", "Stagger", "Stagger_Heavy", "Parried", "Right"))):
    gap = max((ends[a, True][n].translation - ends[b, False][n].translation).length for n in ends[a, True])
    assert gap < .002, (a, "does not join", b, gap)
print("PRESS", [(f, *polar(tip("press")), round(tip("press").z, 3)) for f in range(6) if look("Strike", f)])
print("PINCER", [(f, *polar(tip("pincer")), round(tip("pincer").z, 3)) for f in range(7) if look("Cut", f)])

if PREVIEW:
    view = Preview(rig, (crab,), (700, 560))
    rig.animation_data.action = bpy.data.actions["Idle"]
    HIGH = 1.25
    # The quay's stone, so contact and contrast can be judged.
    bpy.ops.mesh.primitive_plane_add(size=30)
    stone = bpy.data.materials.new("Stone")
    stone.use_nodes = True
    stone.node_tree.nodes.clear()
    paint, end = stone.node_tree.nodes.new("ShaderNodeEmission"), stone.node_tree.nodes.new("ShaderNodeOutputMaterial")
    paint.inputs[0].default_value = (*lin("c4ab90"), 1)
    stone.node_tree.links.new(paint.outputs[0], end.inputs[0])
    bpy.context.object.data.materials.append(stone)
    view.pose("Idle", 1)
    for name, yaw, scale, lift in (("a_front34", 32, 1.75, .42), ("a_front", 0, 1.75, .25), ("a_side", 90, 1.75, .25), ("a_back", 205, 1.75, .5), ("a_top", 0, 1.9, 40), ("a_high", 25, 2.0, HIGH), ("a_game", 25, 6.5, HIGH)):
        view.shot(name, yaw, (0, .1, .34) if scale < 5 else (0, 0, .3), scale, lift)
    for name, clip_, frames in (("b_idle", "Idle", (23,)), ("c_move", "Move", (0, 2, 4, 6)), ("d_windup", "Windup", (4, 18)), ("e_strike", "Strike", (1, 3, 5)), ("f_recover", "Recover", (10, 13, 18)), ("g_cutwind", "Cut_Windup", (22,)), ("h_cut", "Cut", (2, 3, 4, 6)),
                               ("i_cutrec", "Cut_Recover", (4, 10)), ("j_stagger", "Stagger", (2, 6)), ("k_heavy", "Stagger_Heavy", (3, 8, 12)), ("l_parried", "Parried", (3, 9, 24)), ("m_death", "Death", (3, 8, 13, 16, 24, 42)), ("n_tip", "Tip", (2, 5, 8, 10)), ("n_flipped", "Flipped", (0, 8)), ("o_right", "Right", (3, 6, 8, 11))):
        for f in frames:
            view.pose(clip_, f + 1)
            view.shot(f"{name}{f:02d}", 38, (0, .18, .34), 2.1, .42)
            view.shot(f"{name}{f:02d}_high", 20, (0, .18, .30), 2.4, HIGH)

# ---- the exported files open again with everything in them ------------------------------------------------------------------------------
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(ROOT / "QuayCrab.fbx"))
assert {"root", "press", "pincer"} <= {b.name for o in bpy.data.objects if o.type == "ARMATURE" for b in o.data.bones}
print("REIMPORT", [(o.name, o.type, [round(x, 3) for x in o.dimensions]) for o in bpy.data.objects], [m.name for m in bpy.data.materials])
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.scene.render.fps = 30
bpy.ops.import_scene.fbx(filepath=str(ROOT / "QuayCrab_Animations.fbx"))
found = {a.name.split("|")[-1]: round((a.frame_range[1] - a.frame_range[0]) / 30, 3) for a in bpy.data.actions}
print("REIMPORT", len(found), found)
assert set(found) == {"Idle", "Move", "Windup", "Strike", "Recover", "Cut_Windup", "Cut", "Cut_Recover", "Stagger", "Stagger_Heavy", "Parried", "Death", "Tip", "Flipped", "Right"}, found
