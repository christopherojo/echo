"""
The king, and the one in the dark hood, for the story pages.  blender -b --factory-startup -P people.py -- King King1 King2 King3 King4 Hood
King1 to King4 are the same man in the years before he is old (AGES).

Both stand on the Lantern Keeper's own figure (../../LanternKeeper/figure.py): the same bones and clips, other colours and clothes.
For the one in the hood that is the point: it IS the Keeper, only that nobody can see it. The king gets hair, beard and mantle of his own.
"""
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent
KEEPER = ROOT.parents[1] / "LanternKeeper"
sys.path.insert(0, str(KEEPER))
import keeperkit
from keeperkit import *

WHO = [a for a in sys.argv[sys.argv.index("--") + 1:]]
TEXT = (KEEPER / "figure.py").read_text(encoding="utf-8")
PARTS_OF = {}
for piece in re.split(r"(?m)^(?=# ---- )", TEXT)[1:]:
    PARTS_OF[re.match(r"# ---- ([a-z' ]+)", piece).group(1).strip()] = piece


def section(start_):
    return next(v for k, v in PARTS_OF.items() if k.startswith(start_))


def run(text, *changes):
    for a, b in changes:
        assert a in text, a
        text = text.replace(a, b)
    exec(compile(text, "figure.py", "exec"), globals())


def fresh_(prefix):
    BODY.clear(), WEAPON.clear(), HEAD.clear(), TAIL.clear(), PARTS.clear(), REST.clear(), PARENT.clear(), keeperkit._seen.clear()
    start(prefix, "ffc56a", 71)
    lights(prefix + "_")
    run(section("colours"))


def write(name):
    parts = {f"{name}_Body": BODY, **{k.replace("LK_", name + "_"): v for k, v in PARTS.items() if v}}
    for key, objects in parts.items():
        o = joined(objects, key)
        o.parent = rig
        o.modifiers.new("Armature", "ARMATURE").object = rig
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / f"{name}.blend"), compress=True)
    print("FIGURE", name, {k: len(bpy.data.objects[k].data.polygons) for k in parts})


# ---- the king -----------------------------------------------------------------------------------------------------------
# The years before he is the old man everybody knows: hair and beard from their shade to their light, brows; how long the beard is and in how
# many layers it falls; how much higher the hair ends; whether there are lines on his face yet.
AGES = {
    "King1": dict(hair=("2c1a14", "7a4a2c"), brows="3a2218", beard=0., layers=0, up=.135, lines=False),
    "King2": dict(hair=("33201a", "835434"), brows="3a2218", beard=.36, layers=2, up=.085, lines=False),
    "King3": dict(hair=("43342f", "b3a69c"), brows="54433c", beard=.60, layers=3, up=.040, lines=True),
    "King4": dict(hair=("756c75", "dcd5d1"), brows="a59c99", beard=.82, layers=4, up=.0, lines=True),
}


def king(name="King"):
    age = AGES.get(name)
    fresh_("KG")
    globals().update(
        SKIN=lin("8a5a3e"), SKIN_LIT=lin("a87450"), SKIN_DEEP=lin("55321f"), LIP=lin("6d3a30"), STUBBLE=lin("7a5a48"),
        BEARD=lin("e4ded8"), BEARD_LIT=lin("ffffff"), BROW=lin("f1ece6"), GREY=lin("d9d2d2"), GREY_LIT=lin("ffffff"), GREY_DEEP=lin("a59aa8"),
        INDIGO=lin("a3202e"), INDIGO_LIT=lin("c93a3c"), INDIGO_DEEP=lin("611428"), NAVY=lin("e2d3b4"), NAVY_LIT=lin("f3e8cf"), PLUM=lin("7d1c33"),
        CREAM=lin("f4ecdd"), CREAM_OLD=lin("d9c9a6"), ROPE=lin("c99a45"), ROPE_LIT=lin("f1d28a"), LEATHER=lin("4a2a24"), LEATHER_LIT=lin("6d4234"))
    if age:
        deep, light = (lin(c) for c in age["hair"])
        globals().update(GREY_DEEP=deep, GREY=deep.lerp(light, .45), GREY_LIT=light, BEARD=deep.lerp(light, .40), BEARD_LIT=light, BROW=lin(age["brows"]))
    run(section("bones"))
    run(section("how cloth"))
    face = section("the face")
    if age and not age["lines"]:
        face = face[:face.index("# Old lines on his brow")] + face[face.index("# A trimmed grey beard"):]
        face = face.replace("for dz, x1 in ((.0030, .0100), (-.0012, .0112), (-.0052, .0092)):", "for dz, x1 in ():")
    if age and not age["beard"]:                            # nothing on his chin yet, and no shadow of it
        globals().update(STUBBLE=SKIN)
        face = face[:face.index("# A trimmed grey beard")]
    run(face)
    long_beard, layers, up = (age["beard"], age["layers"], age["up"]) if age else (1., 4, 0.)
    white = lambda k: (lambda p: GREY_DEEP.lerp(BEARD_LIT, clamp(.35 + k * .5 + .35 * noise.noise(V((p.x * 60, p.y * 40, p.z * 14))))))
    out_ = lambda p: V((p.x, p.y + .01, 0)) if (V((p.x, p.y + .01, 0))).length > .01 else Y
    # The beard falls from cheek to belt in four layers, each a row of broad locks.
    falls = lambda p: mix(mix({"chest": 1}, {"neck": 1}, ramp(p.z, 1.52, 1.62)), {"head": 1}, ramp(p.z, 1.63, 1.70))
    for layer, (n, wide_, z0, long_, off) in enumerate(((9, 74, 1.722, .270, .000), (8, 60, 1.712, .345, .010), (7, 46, 1.704, .400, .020), (5, 26, 1.700, .440, .030))[:layers]):
        for k in range(n):
            a = radians(lerp(-wide_, wide_, (k + .5 * (layer % 2)) / (n - 1 + .5 * (layer % 2))))
            c = cos(a) ** .8
            far = long_ * long_beard * (.55 + .45 * c) * random.uniform(.9, 1.06)
            top = V((sin(a) * .078, .010 + cos(a) * .086, z0 + .055 * (1 - c)))
            line = [top, top + V((sin(a) * .018, .030 * c + off, -.045)), top + V((sin(a) * .012, .046 * c + off, -far * .45)), top + V((-sin(a) * .020, .040 * c + off, -far * .78)), top + V((-sin(a) * .045 + random.uniform(-.012, .012), .052 * c + off, -far))]
            lock(line, .058, .020, white((k + layer) % 3 / 2), falls, out=out_, n=3, taper=.55, root=.7, five=True)
    for q in (1, -1):                                       # a moustache that joins it
        for dz, w in ((0, .022), (.006, .014)) if layers else ():
            line = [face_at(q * x, z + dz, .006)[0] + Y * o for x, z, o in ((.003, 1.742, .004), (.018, 1.738, .008), (.036, 1.722, .010), (.052, 1.690, .012), (.058, 1.645, .018))]
            lock(line, w, .012, white(1), head, out=out_, n=3, taper=.5, root=.6, five=True)
        # Heavy brows.
        line = [face_at(q * x, z, .004)[0] for x, z in ((.010, 1.818), (.026, 1.827), (.046, 1.824), (.070, 1.812))]
        lock(line, .017 if up < .08 else .012, .010, white(1) if up < .02 else (lambda p: BROW), head, out=lambda p: Y, n=3, taper=.45, root=.7, five=True)
    # Hair, combed back from a high brow and down to the shoulders.
    hair = section("hair")
    run(hair[:hair.index("# One mass first")])
    rows, nape = [], lambda p: mix(mix({"chest": 1}, {"neck": 1}, ramp(p.z, 1.50, 1.58)), {"head": 1}, ramp(p.z, 1.62, 1.72))
    for layer, (n, z1, off) in enumerate(((13, 1.470, .012), (12, 1.530, .022), (11, 1.600, .030))):
        for k in range(n):
            phi = lerp(66, 294, (k + .5 * (layer % 2)) / (n - 1 + .5 * (layer % 2)))
            a = radians(phi)
            s = V((sin(a), cos(a), 0))
            z_ = z1 + up + random.uniform(-.02, .03) + .05 * abs(cos(a / 2 + pi / 2)) * 0
            line = [CROWN_OF + V((s.x * R3.x * r, s.y * R3.y * r, z - 1.826)) + s * o for r, z, o in ((.42, 1.946, .004 + off * .4), (.95, 1.890, off * .8), (1.02, 1.800, off + .006), (1.0, 1.700, off + .010), (1.06, 1.600, off + .014), (1.16, z_, off + .024))]
            lock([p for p in line if p.z >= z_ - .001], .060, .018, white((k * 2 + layer) % 4 / 3), nape, out=lambda p: V((p.x, p.y + .016, 0)), n=3, taper=.62, root=.8, five=True)
    for i, (phi, lift) in enumerate(((-46, .014), (-30, .018), (-14, .020), (2, .022), (18, .020), (34, .018), (50, .014))):
        swept(phi, lift, .050, .9 if i % 2 else .5, to=(0, -.8, .55), far=1., n=2)
    run(section("the trunk").replace('own(BODY[breast_from:], "breast")', ""))
    run(section("legs"))
    run(section("panels"))
    sash = section("the rope sash")
    run(sash[:sash.index("# The guard's white mask")])      # not his mask: that hangs on a guard's belt
    run(section("arms"))
    # The mantle: longer than anybody's, red, with the network's roots in gold growing up in it.
    cloak_text = section("the kind one")
    keep = "\n".join(l for l in cloak_text.splitlines() if not l.startswith("twig(["))
    keep = keep[:keep.index("# Two brass clasps")]
    run(keep, ("return .52 - .24 * clamp((abs(a) - 60) / 100)", "return .13 - .10 * clamp((abs(a) - 60) / 100)"), ('lin("5a3a9a")', 'lin("c2452f")'), ('lin("1f1a48")', 'lin("4d0f22")'),
        (".92, .75, .58]", ".92, .75, .58, .40, .24]"), ("short_cape(KC, cloth, 36, 60)", "None"), ("for a in (64, 100, -100):", "for a in ():"),
        ("collar(KC, robe(INDIGO_DEEP * 1.1), CREAM)", "None"))
    for a0, seed in ((180, 1), (118, 2), (-118, 3), (76, 4), (-76, 5), (150, 6), (-150, 7)):
        rnd = random.Random(seed)
        stem = [(rnd.uniform(-3, 3) * i, .10 + .145 * i) for i in range(8)]
        put = lambda x, z, o=.0075: on_cloak(a0 + x, z, o)
        path = [put(p.x, p.z) for p in spline([(x, 0, z) for x, z in stem], 4)]
        strip(path, [.020 * (1 - .8 * i / (len(path) - 1)) for i in range(len(path))], None, GOLD_LIT, cloak_, into=KC)
        for i, (x, z) in enumerate(stem[1:-1]):
            for q in (1, -1):
                r = rnd.uniform(7, 14) * (1 - i / 9)
                twig_ = [put(x + q * r * t ** 1.2, z + .11 * t - .03 * t * t) for t in steps(0, 1, 5)]
                strip(twig_, [.012, .010, .008, .006, .004, .002], None, GOLD_LIT if q > 0 else GOLD, cloak_, into=KC)
    # Ermine over the shoulders and a high collar.
    fur = lambda p: CREAM.lerp(lin("ffffff"), .5) * (1 + .12 * noise.noise(p * 40))
    short_cape.__globals__["GOLD_DEEP"], keepg = lin("f4ecdd"), GOLD_DEEP
    rows, off = [], (.012, .020, .028, .032, .034, .030, .012)
    for i, t in enumerate((0, .12, .30, .55, .80, .96, 1.)):
        row = []
        for j, u in enumerate(steps(0, 1, 44)):
            e = lerp(30, 46, t ** .8)
            a = lerp(e, 360 - e, u)
            low = 1.372 - .060 * clamp((abs((a + 180) % 360 - 180) - 110) / 70)
            row.append(on_cloak(a, lerp(1.612, low, t) - (.010 * (j % 2) if t > .9 else 0), off[i]))
        rows.append(row)
    sheet(rows, fur, cloak_, .012, False, into=KC, tone=(.80, 1.06), jitter=.02)
    globals()["GOLD_DEEP"] = keepg
    for t, k0 in ((.30, 0), (.58, 1), (.84, 0)):
        for j in range(17):
            u = (j + .5 * k0 + .4) / 17.6
            e = lerp(30, 46, t ** .8)
            a = lerp(e, 360 - e, u)
            low = 1.372 - .060 * clamp((abs((a + 180) % 360 - 180) - 110) / 70)
            c, n = on_cloak(a, lerp(1.612, low, t), .0335)
            fan([c + Z * .010, c + V((n.y, -n.x, 0)) * .005 - Z * .004, c - Z * .018, c - V((n.y, -n.x, 0)) * .005 - Z * .004], c + n * .001, n, INK, cloak_, into=KC)
    collar(KC, fur, CREAM, tall=.075, a0=38, flare=.040)
    for q in (1, -1):                                       # a chain across, and one great stone
        pass
    e = [on_cloak(q * 40, 1.500, .044)[0] for q in (1, -1)]
    links = spline([e[0], e[0].lerp(e[1], .28) + V((0, .040, -.050)), e[0].lerp(e[1], .72) + V((0, .040, -.050)), e[1]], 5)
    for a, b in zip(links, links[1:]):
        band(a.lerp(b, .5), (b - a), .005, .013, .005, GOLD_LIT, chest, 8, into=KC, bevel=0)
    for c in e:
        ball(c, .024, GOLD_LIT, chest, 9, into=KC)
        ball(c + V((0, .012, 0)), .014, lin("7a45d8"), chest, 8, into=KC)
    write(name)


# ---- the one in the hood ------------------------------------------------------------------------------------------------
def hood():
    fresh_("HD")
    dark = lin("1d1a30")
    globals().update(
        SKIN=lin("2a2233"), SKIN_LIT=lin("2f2739"), SKIN_DEEP=lin("1c1626"), LIP=dark, STUBBLE=dark, BEARD=dark, BEARD_LIT=dark, BROW=dark, WHITE_=dark,
        INDIGO=lin("2b2848"), INDIGO_LIT=lin("3d3963"), INDIGO_DEEP=lin("17142a"), NAVY=lin("242039"), NAVY_LIT=lin("2f2a48"), PLUM=lin("261c36"),
        CREAM=lin("4d4660"), CREAM_OLD=lin("393349"), GOLD=lin("4c4668"), GOLD_LIT=lin("5c5580"), GOLD_DEEP=lin("38334f"),
        ROPE=lin("3b3047"), ROPE_LIT=lin("4c3f58"), LEATHER=lin("221b26"), LEATHER_LIT=lin("352b38"))
    for name in ("bones", "how cloth", "the face", "the trunk", "legs", "panels", "arms"):
        run(section(name))
    cloak_text = "\n".join(l for l in section("the kind one").splitlines() if not l.startswith("twig(["))
    run(cloak_text[:cloak_text.index("# Two brass clasps")], ("return .52 - .24 * clamp((abs(a) - 60) / 100)", "return .24 - .12 * clamp((abs(a) - 60) / 100)"), ('lin("5a3a9a")', 'lin("33285c")'), ('lin("1f1a48")', 'lin("100d1f")'),
        ("(.90, 58), (.60, 66)), ((1.54, 17)", "(.90, 40), (.60, 46)), ((1.54, 17)"), ("collar(KC, robe(INDIGO_DEEP * 1.1), CREAM)", "None"), ("for a in (64, 100, -100):", "for a in ():"))
    cloth_ = lambda p: INDIGO.lerp(INDIGO_LIT, clamp(.4 + .8 * noise.noise(V((p.x * 8, p.y * 6, p.z * 6)))))
    up = part("LK_Up")
    # The hood: arches from shoulder to shoulder, one behind the other; the front one hangs over his brow.
    shape = ((.196, .100, 1.836, .138, -.030), (.170, .120, 1.838, .146, -.012), (.110, .142, 1.836, .162, 0), (.030, .156, 1.830, .170, 0), (-.060, .150, 1.822, .158, 0), (-.130, .118, 1.800, .120, 0), (-.176, .062, 1.770, .070, 0))
    rows = []
    for i, (y, rx, cz, rz, dip) in enumerate(shape):
        row = []
        for b in steps(-138, 138, 22):
            a = radians(b)
            low = clamp((abs(b) - 85) / 53)
            p = V((sin(a) * rx * (1 + .22 * low), y - .050 * low * (1 if i < 3 else -.3) + dip * 0, cz + cos(a) * rz + (dip if abs(b) < 60 else 0) - .030 * low))
            n = V((sin(a), -.35 if i > 3 else .1, cos(a))).normalized()
            row.append((p + n * .006 * sin(b * .11 + i * 1.9), n))
        rows.append(row)
    sheet(rows, cloth_, only("head"), .010, False, into=up, tone=(.70, 1.12), jitter=.02)
    sheet([[(p - n * .012, -n) for p, n in r] for r in rows], lin("0c0a14"), only("head"), .002, False, into=up, tone=(1, 1), jitter=0)
    strip([(p + n * .003 + V((0, -.012, 0)), n) for p, n in rows[0]], .012, None, GOLD_LIT, only("head"), into=up)
    # Nothing in it but dark.
    fan([V((sin(a) * .112, .150, 1.800 + cos(a) * .150)) for a in steps(0, 2 * pi, 18)[:-1]], V((0, .140, 1.795)), Y, lin("08060e"), only("head"), into=up)
    # A cowl round the neck, in two folds.
    for k, (r, h, y) in enumerate(((.125, 1.615, .010), (.112, 1.655, .012))):
        tube([V((sin(a) * r, y + cos(a) * r * .95, h + .012 * sin(a * 3 + k) - .030 * cos(a))) for a in steps(-.03 + pi, 2 * pi + .03 + pi, 20)], [.034 + .006 * sin(j * 1.3) for j in range(21)], cloth_, only("chest"), n=7, into=up, bevel=0, caps=(False, False), tone=(.68, 1.10))
    # And the smallest lamp there is, on his breast.
    lamp = part("LK_Lamp")
    c = V((0, .205, 1.395))
    tube([V((.030, .150, 1.560)), c + Z * .034, V((-.030, .150, 1.560))], (.0022,) * 3, lin("6b5a3a"), only("chest"), n=4, into=lamp, bevel=0)
    lathe(c, Z, ((-.026, .009), (-.018, .018), (.012, .018), (.022, .008)), GLOW, only("chest"), 8, into=lamp, **lit("heart_warm"))
    for k in range(4):
        a = pi / 4 + k * pi / 2
        o = V((cos(a), sin(a), 0))
        tube([c + o * .010 - Z * .028, c + o * .020 - Z * .016, c + o * .020 + Z * .012, c + o * .008 + Z * .026], (.0026,) * 4, lin("a5813f"), only("chest"), n=4, into=lamp, bevel=0)
    write("Hood")


for one in ("King", *AGES):
    if one in WHO:
        king(one)
if "Hood" in WHO:
    hood()
