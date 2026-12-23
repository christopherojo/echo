"""Claude's Cinderfin: a furnace lizard with a copper sail, after ChatGPT's docs/splashart/ashforge/fin-and-hook.png.

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
Plates of cooled slag over a body that still glows between them, claws of pale horn, and a fan of copper ribs with hot skin
between them. The sail lies folded along its back and snaps open before it runs. Knee-high; the open sail is 1.35 m.
Writes Cinderfin.fbx, Cinderfin_Animations.fbx, Cinderfin.materials.json and Cinderfin.blend.
"""
import sys
from pathlib import Path
sys.path[:0] = [str(Path(__file__).resolve().parents[1])]
from forgekit import *

ROOT = Path(__file__).resolve().parent
start("CF", HEAT, 21)

# ---- skeleton -------------------------------------------------------------------------------------------------------
HUB, WAIST, NECK, SKULL = V((0, .16, .42)), V((0, -.10, .43)), V((0, .46, .43)), V((0, .72, .47))
JAW = V((0, .78, .415))
LEGS = {}
for n, h, k, s in (("f", (.155, .34, .41), (.370, .215, .475), (.425, .375, .085)), ("b", (.150, -.40, .42), (.375, -.285, .505), (.430, -.520, .085))):
    for side, q in (("r", 1), ("l", -1)):
        LEGS[n + side] = tuple(V((q * v[0], v[1], v[2])) for v in (h, k, s))
TAIL_ = [V(p) for p in ((0, -.58, .42), (0, -.90, .37), (0, -1.24, .30), (0, -1.58, .24), (0, -1.95, .20))]
# The ribs of the sail: where they leave the spine, how far back they lean when open, how long they are.
RIBS = [(.27, -26, .56), (.16, -10, .80), (.04, 8, .92), (-.09, 27, .92), (-.22, 47, .82), (-.35, 68, .64)]
TOP = lambda y: .575 - .10 * (y - .02) ** 2
bones = [("root", (0, 0, 0), (0, 0, .2), None), ("body", HUB, HUB + Y * .25, "root"), ("rump", WAIST, WAIST - Y * .35, "body"),
         ("neck", NECK, SKULL, "body"), ("head", SKULL, SKULL + Y * .34, "neck"), ("jaw", JAW, JAW + Y * .24, "head")]
for i in range(4):
    bones.append((f"tail_{i}", TAIL_[i], TAIL_[i + 1], "rump" if i == 0 else f"tail_{i - 1}"))
RIB = []
for i, (y, lean, long) in enumerate(RIBS):
    base, d = V((0, y, TOP(y) - .02)), V((0, -sin(radians(lean)), cos(radians(lean))))
    RIB.append((base, d, long))
    bones.append((f"rib_{i}", base, base + d * long * .5, "body" if i < 3 else "rump"))
for n, (h, k, s) in LEGS.items():
    bones += [(f"leg_{n}_a", h, k, "body" if n[0] == "f" else "rump"), (f"leg_{n}_b", k, s, f"leg_{n}_a"), (f"leg_{n}_c", s, s - Z * .08, f"leg_{n}_b")]
rig = skeleton(bones)

def trunk(p):
    w = mix({"rump": 1}, {"body": 1}, ramp(p.y, -.24, .06))
    w = mix(w, {"neck": 1}, ramp(p.y, .40, .54))
    w = mix(w, {"head": 1}, ramp(p.y, .68, .78))
    for i in range(4):
        w = mix(w, {f"tail_{i}": 1}, ramp(-p.y, -TAIL_[i].y - .07, -TAIL_[i].y + .07))
    return w
brow, chin = only("head"), only("jaw")

# ---- body: hot inside, plated outside -----------------------------------------------------------------------------------
# y, half width, half height, middle height
GIRTH = [(-1.95, .010, .010, .200), (-1.75, .030, .028, .222), (-1.45, .048, .045, .262), (-1.15, .068, .062, .316), (-.88, .090, .082, .374), (-.62, .125, .110, .415), (-.42, .160, .138, .425), (-.20, .150, .135, .430), (.05, .165, .150, .430),
         (.28, .175, .152, .430), (.44, .125, .118, .435), (.58, .092, .092, .450), (.72, .095, .085, .470), (.80, .080, .070, .478)]
def hide(th, y, out=0.):
    """th: degrees from the spine down its right side."""
    y = clamp(y, GIRTH[0][0], GIRTH[-1][0])
    a, b = next((a, b) for a, b in zip(GIRTH, GIRTH[1:]) if y <= b[0])
    t = ramp(y, a[0], b[0])
    w, h, c = (lerp(a[k], b[k], t) for k in (1, 2, 3))
    s, k = sin(radians(th)), cos(radians(th))
    n = V((s / w, 0, k / h)).normalized()
    return V((s * w, y, c + k * h)) + n * out, n
def ember(p):
    """Brightest under the belly and in the flanks; it dies away down the tail."""
    under = clamp(1.15 - (p.z - .27) * 4.2)
    return EMBER.lerp(HOT, clamp(under + .35 * noise.noise(p * 9))) * (1.05 if p.y > -1 else clamp(1.9 + p.y * .85, .3, 1))
rings([[hide(th, y, -.014)[0] for th in range(0, 360, 30)] for y in [-1.92, -1.6, -1.3, -1.0, -.75, -.55, -.35, -.1, .1, .3, .46, .60, .74]], ember, trunk, bevel=0, tone=(.86, 1.08))
# Glowing seams along the flanks, where the plates leave off.
for s in (-1, 1):
    for th, a, b, r in ((108, -.52, .40, .016),):
        tube([hide(s * (th + 6 * sin(y * 19 + th)), y, -.004)[0] for y in steps(a, b, 9)], [.002] + [r] * 8 + [.002], GLOW, trunk, n=4, bevel=0, mat="glow", tone=(1, 1), jitter=0)
# Plates, from the tail forward so that each lies over the next one behind it.
y, k = -1.86, 0
while y < .66:
    a, b = next((a, b) for a, b in zip(GIRTH, GIRTH[1:]) if y <= b[0])
    w = lerp(a[1], b[1], ramp(y, a[0], b[0]))
    long = clamp(w * 1.45, .066, .215)
    on_tail = y < -.60
    # On the tail the plates go nearly all round; on the body they leave the belly bare.
    reach = 150 if on_tail else 104
    count = max(5, round(w * 2 * pi * (reach / 180) / clamp(w * .86, .046, .128)))
    count += (count + k) % 2
    for j in range(count):
        th = -reach + 2 * reach * (j + .5) / count
        if not on_tail and abs(th) < 13 and -.40 < y < .30:
            continue                                                   # the sail stands here
        p, n = hide(th, y + random.uniform(-.006, .006), .004)
        ridge = abs(th) < 26
        tint = (BASALT if (j + k) % 3 else CINDER) * random.uniform(.80, 1.04)
        scale(p, (0, -1, .10), n, long * (1.35 if ridge else 1.15) * random.uniform(.92, 1.08), 2 * w * pi * (reach / 180) / count * 1.32, trunk, tint, lift=.62 if ridge else .36)
    y, k = y + long * .60, k + 1
# A row of spines between the shoulders and the skull, and small ones down the tail.
for y, high in ((.36, .085), (.45, .080), (.54, .072), (.62, .062)):
    p, n = hide(0, y, .015)
    scale(p, (0, -.8, .75), (0, .6, .8), high * 1.7, .052, trunk, CINDER, lift=.7)
for i, y in enumerate(steps(-.68, -1.55, 7)):
    p, n = hide(0, y, .012)
    scale(p, (0, -.85, .6), (0, .5, .85), .10 - .007 * i, .036 - .002 * i, trunk, CINDER, lift=.7)

# ---- the sail ---------------------------------------------------------------------------------------------------------------
def on_rib(i, t):
    """A rib bows backward toward its tip."""
    base, d, long = RIB[i]
    back = V((0, -d.z, d.y))
    return base + d * long * t - back * 0 + V((0, -1, 0)) * (.13 * long * t * t) - Z * (.03 * long * t * t)
def skin_tint(p, t):
    c = HOT.lerp(FLAME, clamp(t * 2.6)) if t < .38 else FLAME.lerp(EMBER, clamp((t - .38) * 3.)) if t < .72 else EMBER.lerp(COPPER, clamp((t - .72) * 4.))
    return c * (1 + .22 * noise.noise(V((p.y * 13, p.z * 13, 1))))
for i in range(5):
    # Between two ribs the skin hangs in a bow: deepest halfway.
    rows, cols = steps(.04, .90, 7), steps(0, 1, 6)
    grid, far = [], {}
    for t in rows:
        line = []
        for u in cols:
            bow = 1 - .20 * sin(pi * u) * t ** 1.5
            p = on_rib(i, t * bow).lerp(on_rib(i + 1, t * bow), u)
            p += X * .016 * sin(pi * u) * sin(pi * t) * (1 if i % 2 else -1)
            line.append((p, X))
            far[tuple(round(c, 4) for c in p)] = (u, t)
        grid.append(line)
    def weight(p, i=i):
        a, b = on_rib(i, .5) - RIB[i][0], on_rib(i + 1, .5) - RIB[i + 1][0]
        # How far it is between the two ribs, by angle about where they would meet.
        da = abs((V((0, p.y, p.z)) - RIB[i][0]).normalized().cross(a.normalized()).x) * (V((0, p.y, p.z)) - RIB[i][0]).length
        db = abs((V((0, p.y, p.z)) - RIB[i + 1][0]).normalized().cross(b.normalized()).x) * (V((0, p.y, p.z)) - RIB[i + 1][0]).length
        return mix({f"rib_{i}": 1}, {f"rib_{i + 1}": 1}, da / max(1e-5, da + db))
    height = lambda p: clamp((V((0, p.y, p.z)) - V((0, -.04, .52))).length / .86)
    sheet(grid, lambda p: skin_tint(p, height(p)), weight, .010, False, tone=(.92, 1.08), jitter=.02)
    hem = [on_rib(i, .90 * (1 - .20 * sin(pi * u) * .854)).lerp(on_rib(i + 1, .90 * (1 - .20 * sin(pi * u) * .854)), u) for u in steps(0, 1, 9)]
    tube(hem, [.013] * 9, worn(COPPER, 9), weight, n=5, bevel=0, tone=(.7, 1.2))
for i, (base, d, long) in enumerate(RIB):
    ts = steps(0, 1, 7)
    tube([on_rib(i, t) for t in ts], [.031 * (1 - .66 * t) + .003 for t in ts], worn(COPPER, 9), only(f"rib_{i}"), n=6, bevel=0, tone=(.6, 1.2))
    # Sharp copper tips, and rivets where the skin is fixed.
    tip, way = on_rib(i, 1), (on_rib(i, 1) - on_rib(i, .9)).normalized()
    hull([tip - way * .05 + V(q) for q in ((.013, 0, 0), (-.013, 0, 0), (0, .016, .01), (0, -.016, -.01))] + [tip + way * .055], COPPER_LIT, only(f"rib_{i}"), bevel=0, tone=(.7, 1.15))
    for t in (.36, .66):
        for q in (-1, 1):
            stud(on_rib(i, t) + X * q * .018 * (1 - .5 * t), X * q, .013, COPPER_LIT, only(f"rib_{i}"), jitter=.02)
# The copper keel the ribs turn on.
rings([oval_ for oval_ in [[V((cos(a) * w, y, TOP(y) - .022 + sin(a) * h)) for a in [2 * pi * k / 8 for k in range(8)]] for y, w, h in ((-.44, .012, .012), (-.38, .030, .026), (-.05, .034, .030), (.24, .032, .028), (.32, .012, .012))]], worn(RUST, 10), trunk, **metal)

# ---- head -------------------------------------------------------------------------------------------------------------------
at = lambda x, y, z: SKULL + V((x * 1.38, y * 1.20 - .112 * max(0, y - .12) / .22, z * 1.40))
def skull(profile, tint, weight, n=10, **kw):
    rings([[at(cos(a) * w, y, z + (sin(a) * (up if sin(a) > 0 else low))) for a in [2 * pi * (k + .5) / n for k in range(n)]] for y, w, up, low, z in profile], tint, weight, **{**rocky, **kw})
dark = worn(BASALT, 12)
skull(((-.05, .070, .062, .060, .0), (.03, .105, .085, .050, .005), (.11, .108, .080, .036, .0), (.20, .084, .062, .030, -.010), (.29, .060, .046, .026, -.018), (.345, .034, .026, .018, -.024)), dark, brow)
# The mouth: hot inside, a row of small teeth above and below.
skull(((.02, .078, .010, .020, -.045), (.14, .080, .010, .020, -.040), (.26, .052, .008, .016, -.044), (.325, .024, .006, .010, -.044)), GLOW, brow, mat="glow", tone=(1, 1), jitter=0, bevel=0)
skull(((-.02, .070, .012, .044, -.075), (.06, .088, .012, .050, -.078), (.16, .076, .012, .042, -.076), (.25, .052, .010, .032, -.072), (.315, .026, .008, .020, -.068)), dark, chin)
skull(((.04, .064, .010, .006, -.066), (.15, .058, .010, .006, -.064), (.25, .036, .008, .005, -.062)), GLOW, chin, mat="glow", tone=(1, 1), jitter=0, bevel=0)
for s in (-1, 1):
    for y, w in ((.10, .098), (.155, .088), (.21, .074), (.262, .060), (.305, .045)):
        hull([at(s * w + dx, y + dy, -.030) for dx, dy in ((-.010, 0), (.006, .012), (.006, -.012))] + [at(s * (w - .004), y, -.064)], CLAW, brow, bevel=0)
        hull([at(s * (w - .016) + dx, y + dy + .022, -.074) for dx, dy in ((-.008, 0), (.006, .010), (.006, -.010))] + [at(s * (w - .016), y + .022, -.046)], CLAW, chin, bevel=0)
    # The eye glows under a heavy brow.
    ball(at(s * .083, .115, .030), .026, GLOW, brow, 8, mat="glow", tone=(1, 1), jitter=0)
    hull([at(s * x, y, z) for x, y, z in ((.060, .02, .078), (.112, .04, .066), (.112, .12, .062), (.090, .175, .040), (.050, .17, .066), (.104, .06, .046), (.106, .12, .046))], CINDER, brow, **rocky)
    # Plates on the cheek, and a crown swept back.
    scale(at(s * .100, .035, -.015), (s * .35, -1, -.10), (s, 0, .1), .150, .075, brow, BASALT, lift=.5)
    scale(at(s * .092, .000, -.055), (s * .25, -1, -.35), (s, 0, -.3), .120, .060, brow, BASALT * .9, lift=.5)
    scale(at(s * .078, -.015, .052), (s * .45, -1, .42), (s * .5, 0, .85), .185, .060, brow, CINDER, lift=.55)
    scale(at(s * .040, .005, .078), (s * .18, -1, .60), (s * .2, 0, 1), .200, .056, brow, CINDER, lift=.55)
    scale(at(s * .050, .165, .050), (s * .05, -1, .28), (s * .3, 0, 1), .105, .056, brow, BASALT, lift=.4)
    scale(at(s * .036, .245, .026), (0, -1, .22), (s * .3, 0, 1), .085, .046, brow, BASALT, lift=.35)
    hull([at(s * x, y, z) for x, y, z in ((.014, .318, -.006), (.026, .300, .004), (.024, .326, -.014), (.012, .334, -.012))], SOOT * .5, brow, bevel=0)
    # Along the jaw.
    for y, w in ((.03, .082), (.11, .082), (.19, .066)):
        scale(at(s * w, y, -.092), (s * .15, -1, -.15), (s, 0, -.25), .095, .050, chin, BASALT * .92, lift=.4)
scale(at(0, .075, .088), (0, -1, .35), (0, 0, 1), .150, .070, brow, CINDER, lift=.5)

# ---- legs --------------------------------------------------------------------------------------------------------------------
for n, (h, k, s) in LEGS.items():
    a, b, c = (only(f"leg_{n}_{j}") for j in "abc")
    q, front = (1 if h.x > 0 else -1), n[0] == "f"
    fat = .098 if front else .108
    limb = lambda p, h=h: ember(V((p.x, p.y, .33))).lerp(BASALT * .8, clamp(1.9 - (V(p) - h).length / .085)) * .8
    tube([h - X * q * .06, h.lerp(k, .4), h.lerp(k, .85), k], (fat, fat * 1.02, fat * .84, fat * .70), limb, a, n=8, bevel=0)
    tube([k, k.lerp(s, .35), k.lerp(s, .8), s], (fat * .70, fat * .74, fat * .58, fat * .50), limb, b, n=8, bevel=0)
    for bone, p0, p1, r0, r1, rows in ((a, h, k, fat * 1.02, fat * .78, 3), (b, k, s, fat * .80, fat * .54, 4)):
        d, u, w = frame_of(p1 - p0)
        for i in range(rows):
            t = (i + .35) / rows
            r = lerp(r0, r1, t)
            for j in range(6):
                o = u * cos(j * pi / 3 + i * .52) + w * sin(j * pi / 3 + i * .52)
                if o.dot(V((q * .35, 0, 1))) < -.72:
                    continue                                           # the inside glows through
                scale(p0.lerp(p1, t) + o * r * .92, d, o, .165 if bone is a else .135, r * 1.40, bone, (BASALT if (i + j) % 3 else CINDER) * random.uniform(.8, 1.04), lift=.34)
    # The shoulder and the haunch.
    for o, w in ((V((q * .55, 0, .85)), 1.9), (V((q * .8, .75, .35)), 1.5), (V((q * .8, -.75, .35)), 1.5)):
        o.normalize()
        scale(h + o * fat * .80, k - h, o, .200, fat * w, a, CINDER if w > 1.6 else BASALT, lift=.25)
    # A spur at the elbow or the heel.
    scale(k + Z * .035, (q * .4, -1 if front else .5, .65), (0, .3, 1), .160, .062, a, CINDER, lift=.5)
    # A splayed paw with three long claws before and one behind.
    hull([s + V((q * x, y, z)) for x, y, z in ((-.045, -.045, .025), (.045, -.045, .025), (.052, .040, .020), (-.050, .040, .020), (-.058, -.050, -.070), (.058, -.050, -.070), (.066, .070, -.072), (-.062, .070, -.072), (0, .085, -.050))], dark, c, **rocky)
    for toe, x in ((-32, -.045), (0, .004), (32, .052)):
        d = V((q * sin(radians(toe)), cos(radians(toe)), 0))
        base = s + V((q * x, .045, -.050))
        tube([base, base + d * .055 + Z * .012, base + d * .100 - Z * .008], (.030, .027, .021), dark, c, n=6, bevel=0, tone=(.62, 1.1))
        scale(base + d * .045 + Z * .022, d, Z, .085, .046, c, CINDER, lift=.3)
        claw(base + d * .095 - Z * .006, d, .078, .017, c)
    claw(s + V((-q * .02, -.045, -.045)), (-q * .3, -1, 0), .060, .014, c)

# ---- poses ---------------------------------------------------------------------------------------------------------------------
BASE = dict(x=0., y=0., z=-.055, pitch=0., roll=0., yaw=0., arch=0., bend=0., neck=0., nyaw=0., head=0., hyaw=0., hroll=0., jaw=0., tail=0., curl=0., hook=27., twag=0., wave=0., sail=0., flap=0.,
            **{k + n: 0. for n in LEGS for k in ("fwd_", "up_", "out_", "paw_", "air_")})
POLE = lambda h, k, s: ((k - h) - (s - h).normalized() * (k - h).dot((s - h).normalized())).normalized()
CHAINS = {n: Chain(h, k, s, POLE(h, k, s)) for n, (h, k, s) in LEGS.items()}
FOLDED = [100, 90, 76, 59, 41, 22]                                      # how far each rib turns back (degrees) to lie along the spine
def solve(p):
    d = {"root": Matrix()}
    d["body"] = B = move((p["x"], p["y"], p["z"])) @ turn(HUB, -p["yaw"], "Z") @ turn(HUB, p["pitch"], "X") @ turn(HUB, p["roll"], "Y")
    d["rump"] = R = B @ turn(WAIST, -p["bend"], "Z") @ turn(WAIST, p["arch"], "X")
    d["neck"] = B @ turn(NECK, -p["nyaw"], "Z") @ turn(NECK, -p["neck"], "X")
    d["head"] = d["neck"] @ turn(SKULL, -p["hyaw"], "Z") @ turn(SKULL, -p["head"], "X") @ turn(SKULL, p["hroll"], "Y")
    d["jaw"] = d["head"] @ turn(JAW, -p["jaw"], "X")
    up = R
    for i in range(4):
        # The wave runs down the tail; its lift is shared out evenly.
        up = up @ turn(TAIL_[i], -p["tail"] / 4 - p["curl"] * i / 3, "X") @ turn(TAIL_[i], p["twag"] * (.5 + .25 * i) + p["wave"] * sin(1.1 * i) + p["hook"] * (.35 + .43 * i), "Z")
        d[f"tail_{i}"] = up
    for i, (base, _, _) in enumerate(RIB):
        fold = lerp(FOLDED[i], 0., clamp(p["sail"], -.05, 1.12)) + p["flap"] * (i - 2.5)
        d[f"rib_{i}"] = (B if i < 3 else R) @ turn(base, fold, "X")
    for n, (h, k, s) in LEGS.items():
        q, up = (1 if h.x > 0 else -1), B if n[0] == "f" else R
        stood = s + V((q * p["out_" + n], p["fwd_" + n], p["up_" + n]))
        goal = up.inverted() @ stood.lerp(up @ stood, p["air_" + n])
        a, b, ankle = CHAINS[n].solve(goal)
        if p["air_" + n] == 0 and p["up_" + n] == 0:
            fault("paw off its mark", (ankle - goal).length)
        d[f"leg_{n}_a"], d[f"leg_{n}_b"] = up @ a, up @ b
        level = (up.to_3x3().to_quaternion().slerp(Matrix.Identity(3).to_quaternion(), 1 - p["air_" + n])).to_matrix().to_4x4()
        d[f"leg_{n}_c"] = move(up @ ankle) @ level @ Matrix.Rotation(radians(-p["paw_" + n]), 4, "X") @ move(-s)
    return d

every = lambda k, v, legs=LEGS: {k + n: v for n in legs}
FORE, HIND, RIGHT, LEFT = ("fr", "fl"), ("br", "bl"), ("fr", "br"), ("fl", "bl")
make = lambda name, *keys, also=None: clip(name, BASE, solve, *keys, also=also)

def crawl(f, loop, step, high, sway, rise, size=1.):
    """Diagonal pairs, the body bending side to side between them."""
    out, stand = {}, loop / 2
    for n in LEGS:
        t = (f + (0 if n in ("fr", "bl") else stand)) % loop
        u = max(0, (t - stand) / stand)
        out["fwd_" + n] = step * (.5 - t / stand) if t <= stand else step * (EASE["inout"](u) - .5)
        out["up_" + n], out["paw_" + n] = high * sin(pi * u), 34 * sin(pi * min(1, u * 1.4)) * (u < .71)
    a = 2 * pi * f / loop
    return {**out, "z": rise * cos(2 * a), "yaw": sway * cos(a), "bend": -2 * sway * cos(a), "nyaw": -sway * 1.1 * cos(a), "hyaw": -sway * .4 * cos(a), "roll": 3 * size * sin(a), "twag": sway * 1.3 * sin(a - .9), "wave": sway * 1.2 * cos(a - 1.)}
def breathe(f):
    a = 2 * pi * f / 60
    flick = lambda at_, n: sin(pi * (f - at_) / n) ** 2 if at_ <= f <= at_ + n else 0
    return {"z": -.012 + .010 * cos(a), "neck": -4 * sin(a), "twag": 9 * sin(a), "wave": 10 * cos(a), "sail": .05 + .04 * sin(a) + .16 * flick(34, 12), "hyaw": 20 * flick(8, 20) - 16 * flick(36, 16), "jaw": 10 * flick(30, 8) + 3, "hroll": 8 * flick(12, 12), "up_fl": .05 * flick(48, 7), "fwd_fl": .03 * flick(48, 9)}
both = lambda *parts: {k: sum(p.get(k, 0) for p in parts) for k in set().union(*parts)}
def shudder(f, a, b, size):
    k = max(0, sin(pi * (f - a) / (b - a))) if a <= f <= b else 0
    return {"flap": size * sin(f * 2.4) * k, "x": .006 * sin(f * 2.9) * k * size}

COILED = dict(y=-.16, z=-.085, pitch=-7., arch=6., neck=-20., head=24., jaw=26., sail=1., tail=30., curl=8., **every("fwd_", .06, FORE), **every("fwd_", .10, HIND), **every("out_", .05))
RUN = dict(z=-.050, pitch=-2., neck=8., head=2., jaw=20., sail=1., tail=6., **every("out_", .03))
CLIPS = [
    make("Idle", (0, "line", {}), (60, "line", {}), also=breathe),
    make("Move", (0, "line", dict(sail=.08, tail=4.)), (14, "line", {}), also=lambda f: crawl(f, 14, .30, .075, 11, .010)),
    # Low and quiet first; then the sail snaps open, rattles, and it sinks back on its haunches with its mouth open.
    make("Windup", (0, "line", {}), (4, "out", dict(y=-.04, z=-.06, neck=8., sail=-.04)), (8, "out", dict(y=-.08, z=-.02, pitch=5., neck=-24., head=12., jaw=34., sail=1.12, tail=24.)), (10, "inout", dict(sail=.96)),
         (15, "inout", COILED), (23, "line", dict(y=-.18, z=-.095)), also=lambda f: shudder(f, 9, 23, 2.2)),
    make("Charge", (0, "line", RUN), (8, "line", {}), also=lambda f: both(crawl(f, 8, .62, .11, 15, .018, 1.6), {"flap": 1.2 * sin(f * pi / 2)})),
    # Skids, swings its tail round, folds the sail and shakes itself.
    make("Recover", (0, "line", dict(RUN, **every("fwd_", .12, FORE), **every("fwd_", .14, HIND))), (4, "out", dict(z=-.10, y=-.05, pitch=7., neck=-14., head=10., sail=.8, tail=20., twag=22., bend=14.)), (11, "inout", dict(z=-.075, pitch=2., sail=.25, twag=-14., bend=-8., jaw=30., neck=6., **every("fwd_", .04))),
         (20, "inout", dict(sail=.05, twag=4., bend=0., jaw=14., head=0.)), (30, "inout", BASE), also=lambda f: {"z": .012 * sin(f * .8) * (f > 8), "neck": 6 * sin(f * .8) * (8 < f < 28)}),
    # Runs into something: folds up on itself and lies there with its legs out, the sail askew.
    make("Dazed", (0, "line", dict(RUN)), (2, "out", dict(y=-.02, pitch=12., arch=-22., neck=30., head=-20., sail=.7, tail=70., **every("air_", 1., HIND), **every("up_", .12, HIND))), (7, "out", dict(y=-.20, z=.02, pitch=-6., neck=-16., head=-10., sail=.4)),
         (11, "in", dict(z=-.245, pitch=0., arch=0., neck=10., head=6., jaw=38., sail=.15, tail=6., **every("air_", 0.), **every("up_", 0.), **every("out_", .12), **every("fwd_", .10, FORE), **every("fwd_", -.12, HIND))), (42, "line", dict(sail=.10)), (50, "inout", dict(BASE, z=-.05)), (56, "inout", BASE),
         also=lambda f: {"hyaw": 18 * sin(f * .42) * clamp((f - 10) / 6) * clamp((46 - f) / 8), "hroll": 14 * sin(f * .42 + 1) * clamp((f - 10) / 6) * clamp((46 - f) / 8), "twag": 10 * sin(f * .3)}),
    # The open sail takes a blow from above: it springs flat and flares up again.
    make("Catch", (0, "line", dict(sail=.6)), (2, "out", dict(z=-.15, sail=1.1, pitch=-3., neck=16., jaw=30., **every("out_", .06))), (6, "out", dict(z=-.10, sail=1.)), (13, "inout", dict(BASE, sail=.3)), also=lambda f: shudder(f, 1, 9, 5.)),
    make("Stagger", (0, "line", {}), (2, "out", dict(y=-.07, z=-.03, pitch=9., neck=-26., head=-14., hroll=14., jaw=34., sail=.35, twag=18.)), (6, "inout", dict(y=-.03, z=-.04, pitch=-3., neck=12., hroll=-8., sail=.12, twag=-10.)), (12, "spring", BASE)),
    # Rolled up onto its hind legs, belly bare, then down flat.
    make("Stagger_Heavy", (0, "line", {}), (4, "out", dict(y=-.18, z=.17, pitch=38., roll=16., yaw=-12., neck=-24., head=-26., jaw=40., sail=.9, tail=118., curl=20., **every("air_", 1., FORE), **every("up_", .06, FORE), **every("paw_", 34., FORE))), (9, "inout", dict(pitch=40., roll=-8., neck=-6., tail=130.)),
         (13, "in", dict(BASE, y=-.10, z=-.17, pitch=-4., neck=20., head=8., jaw=24., sail=.2, tail=18., **every("out_", .10))), (20, "spring", BASE)),
    # Goes over on its back, the sail crumples, the legs draw in and the glow goes with them.
    make("Death", (0, "line", {}), (4, "out", dict(z=.12, pitch=26., roll=24., neck=-30., head=-20., jaw=44., sail=1., tail=90., hook=6., **every("air_", 1.), **every("up_", .05))), (11, "in", dict(z=-.215, pitch=6., roll=104., x=.10, neck=10., sail=.45, tail=10., curl=12., hook=-6., **every("up_", .20, RIGHT), **every("up_", .08, LEFT), **every("out_", -.26, RIGHT), **every("out_", -.05, LEFT))),
         (15, "out", dict(z=-.175, roll=96.)), (19, "in", dict(z=-.22, roll=106., head=14., jaw=20.)), (40, "inout", dict(sail=.05, curl=16., neck=24., **every("up_", .22, RIGHT), **every("up_", .14, LEFT), **every("out_", -.28, RIGHT), **every("out_", -.10, LEFT))), (50, "line", {})),
]
beast, _ = finish(ROOT, "Cinderfin", rig, "CinderfinBody", actions=CLIPS, strength=2.2)
span = beast.data.vertices
print("SIZE x", [round(f(v.co.x for v in span), 3) for f in (min, max)], "y", [round(f(v.co.y for v in span), 3) for f in (min, max)], "z", [round(f(v.co.z for v in span), 3) for f in (min, max)])
if PREVIEW:
    view = Preview(rig, (beast,), (760, 560), line=.004)
    snow_ground("b89a92")
    def look(name, clip_, frame, yaw, scale=2.7, focus=(0, -.15, .45), lift=.45):
        view.pose(clip_, frame)
        view.shot(name, yaw, focus, scale, lift)
    look("a_front", "Windup", 18, 32)
    look("a_side", "Windup", 18, 90, lift=.2)
    look("a_back", "Windup", 18, 150)
    look("a_idle", "Idle", 1, 40)
    look("a_idleside", "Idle", 1, 90, lift=.15)
    look("a_head", "Windup", 18, 40, .95, (0, .72, .45), .25)
    for k, f in enumerate((1, 3, 5, 7)):
        look(f"b_charge{k}", "Charge", f, 70)
    for k, f in enumerate((1, 5, 8, 12)):
        look(f"b_move{k}", "Move", f, 70)
    for k, (c, f) in enumerate((("Windup", 5), ("Windup", 9), ("Recover", 5), ("Recover", 12), ("Dazed", 4), ("Dazed", 24), ("Stagger_Heavy", 6), ("Stagger", 3), ("Death", 6), ("Death", 13), ("Death", 45), ("Catch", 3))):
        look(f"c_{k:02}{c}", c, f, 55)
lowest(rig, beast, CLIPS, -.30)
reopened(ROOT, "Cinderfin", ("root", "head", "jaw", "rib_2", "tail_3"), ("Idle", "Move", "Windup", "Charge", "Recover", "Dazed", "Catch", "Stagger", "Stagger_Heavy", "Death"))
