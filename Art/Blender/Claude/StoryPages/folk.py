"""
The lost one in every age, and children: all from the kite maker's own model, with hair, coat and face as the pages need them.
A boy, a man and an old man have the same dark curls (white at the end), the same red coat and the same way of standing.
"""
import numpy as np

from plants import ball
from scenes import faced, lost, sheet, stick, V
from stagekit import bpy, lin, Matrix

_hair = []
WHITE, CURLS = "e9e4e6", "2a1d22"
#            size, how large the head is, hair, coat, cape, skin
AGES = dict(boy=(.70, 1.30, CURLS, "e04a3e", "f57a62", "ecb794"), man=(1.03, 1.0, CURLS, "cf443c", "e76a58", "dfa680"), old=(.95, 1.02, WHITE, "b0584f", "c67a6c", "dcae92"))


def _pieces(o):
    at, root = [o.matrix_world @ v.co for v in o.data.vertices], list(range(len(o.data.vertices)))

    def find(i):
        while root[i] != i:
            root[i] = root[root[i]]
            i = root[i]
        return i
    for e in o.data.edges:
        root[find(e.vertices[0])] = find(e.vertices[1])
    out = {}
    for i in range(len(at)):
        out.setdefault(find(i), []).append(i)
    return at, list(out.values())


def _hair_of(s):
    """Which faces of the kite maker's body are his hair: the locks and the cap under them, as he stands at rest."""
    if not _hair:
        f = s.cast("Kite")
        o = next(m for m in f.meshes if m.name.startswith("KiteMaker_Body"))
        at, parts = _pieces(o)
        mine = set()
        for q in parts:
            top, low, y = max(at[i].z for i in q), min(at[i].z for i in q), np.mean([at[i].y for i in q])
            if len(q) in (28, 16) and top >= 1.605 or len(q) == 100 and top > 1.70 or len(q) == 28 and low > 1.42 and y < -.08:
                mine |= set(q)
        _hair.extend(g.index for g in o.data.polygons if g.vertices[0] in mine)
        for m in f.objects + [f.root]:
            s.mine.remove(m)
            bpy.data.objects.remove(m)
    return _hair


def body_of(f):
    return next(o for o in f.meshes if o.name.startswith("KiteMaker_Body"))


def one(s, clip="KiteMaker_Stand", hair=CURLS, coat=None, cape=None, skin=None, head=1., share=.5, **paint):
    """The kite maker in other colours; head: how large his head is on his shoulders."""
    known = list(_hair_of(s))
    f = lost(s, clip, share)
    o = body_of(f)
    m = next(q for q in o.data.materials if q and q.name.startswith("KM_skin")).copy()
    m.name, m["flat"] = "KM_hair", lin(hair)
    o.data.materials.append(m)
    for i in known:
        o.data.polygons[i].material_index = len(o.data.materials) - 1
    for name, colour in (("KM_coat", coat), ("KM_cape", cape), ("KM_skin", skin)):
        if colour:
            next(q for q in o.data.materials if q and q.name.startswith(name))["flat"] = lin(colour)
    f.rig.pose.bones["head"].scale = (head,) * 3
    bpy.context.view_layer.update()
    return f.paint(**paint)


def on_head(s, f, make):
    """What `make` builds round a head at rest goes with the head as it is now."""
    before = len(s.mine)
    make()
    made = s.mine[before:]
    m = f.matrix("head") @ f.rig.data.bones["head"].matrix_local.inverted()
    for o in made:
        o.matrix_world = m @ o.matrix_world
        o.visible_shadow = False
    bpy.context.view_layer.update()
    f.objects = [*f.objects, *made]
    return f


def laughs(s, f, tears=False):
    """Eyes shut to bows and the mouth wide open."""
    dark, y = "2a1820", .088

    def make():
        for k in (-1, 1):
            stick(s, [V((k * .034 + x, y + .006 - 4 * x * x, 1.602 + .016 * (1 - (x / .018) ** 2))) for x in (-.018, -.009, 0, .009, .018)], .0056, dark, r1=.0050)
            stick(s, [V((.014 * k, y + .008, 1.650)), V((.034 * k, y + .006, 1.660)), V((.056 * k, y - .010, 1.648))], .0052, dark, r1=.0034)
        # Broad and round below, as one laughs; round all over would be a scream.
        w, at = .036, lambda x, z, d=0.: V((x, y + .010 + d - 6 * x * x, z))
        top = lambda x: 1.543 + .007 * (x / w) ** 2
        low = lambda x: top(x) - .036 * np.sqrt(max(0, 1 - (x / w) ** 2))
        xs = np.linspace(-w, w, 11)
        sheet(s, "Mouth", "6a1f2a", [*(at(x, top(x)) for x in xs), *(at(x, low(x)) for x in xs[-2:0:-1])])
        sheet(s, "Teeth", "fff6ee", [*(at(x, top(x), .002) for x in xs[1:-1]), *(at(x * .92, max(low(x), top(x) - .010), .002) for x in xs[-2:0:-1])])
        sheet(s, "Tongue", "e8857c", [at(np.cos(a) * .016, 1.516 + np.sin(a) * .0075, .002) for a in np.linspace(0, 6.283, 13)[:-1]])
    return on_head(s, f, make)


def bearded(s, f, colour, long=0.):
    def make():
        for x, z, r in ((0, 1.492, .036), (-.030, 1.500, .030), (.030, 1.500, .030), (-.056, 1.524, .024), (.056, 1.524, .024), (0, 1.470 - long * .4, .026 + .010 * long), (0, 1.452 - long, .015 + .012 * long)):
            ball(s, (x, .082 - 5 * x * x, z), (r, r * .62, r * 1.05), colour, detail=2, rough=.06, seed=int(100 * (x + z)))
        for k in (-1, 1):
            ball(s, (.017 * k, .100, 1.547), (.019, .010, .0085), colour, 14 * k)
    return on_head(s, f, make)


def curls(s, f, colour, seed=1):
    """More hair over his own, in one colour: from afar the ink round his thin locks would make every head black."""
    q = np.random.default_rng(seed)

    def make():
        for k in range(17):
            a, up = k * 2.4, (k + .5) / 17
            r = np.sqrt(1 - (up * .96) ** 2)
            x, y, z = .100 * r * np.sin(a), -.012 + .100 * r * np.cos(a), 1.618 + .100 * up
            if y > .055 and z < 1.665:                      # not over his face
                continue
            ball(s, (x, y, z), q.uniform(.034, .046), colour, detail=2, rough=.10, seed=seed + k)
    return on_head(s, f, make)


def aged(s, age, x, y, z, clip="KiteMaker_Stand", mood="glad", size=1., **paint):
    """The lost one as a boy, a man or an old man, standing at a place. To be turned and posed, and then to get his face (`face_of`)."""
    k, head, hair, coat, cape, skin = AGES[age]
    f = one(s, clip, hair, coat, cape, skin, head, **paint)
    f.age = age
    f.at(x, y, z, size=k * size)
    return curls(s, f, hair) if age == "old" else f


def face_of(s, f, mood="glad"):
    laughs(s, f) if mood == "laugh" else faced(s, f, mood)
    if f.age == "man":
        bearded(s, f, "33242a")
    if f.age == "old":
        bearded(s, f, "f1edec", .05)
        for k in (-1, 1):                                   # white brows
            on_head(s, f, lambda k=k: ball(s, (.036 * k, .094, 1.645), (.022, .010, .008), "f4f0ee", 8 * k))
    return f


def staff(s, f, side="_r", ahead=(.30, .30), tall=1.02):
    """The old man's stick, in his hand and on the ground."""
    m = f.root.matrix_world
    top = m @ V((ahead[0], ahead[1], tall))
    foot = m @ V((ahead[0] * 1.05, ahead[1] * 1.15, 0))
    f.reach(side, top, (.7 if side == "_r" else -.7, -.5, -.6)).fingers(side, .8)
    r = m.to_scale().x
    o = stick(s, [foot, foot.lerp(top, .5) + V((.01, 0, 0)), top + V((0, 0, .05)) * r], .022 * r, "7a5238", r1=.026 * r)
    f.objects = [*f.objects, o]
    return f


KIDS = (dict(coat="4f9fd0", cape="7fc4e6", hair="b8702e", skin="edbd9a"), dict(coat="7fb04c", cape="a9cf6e", hair="2b2228", skin="a56a48"), dict(coat="f0b53c", cape="f7d272", hair="6a3a22", skin="e2a882"),
        dict(coat="b978c4", cape="d5a2dc", hair="e6c46a", skin="f2c9ac"), dict(coat="e9e0d0", cape="f0785c", hair="8f3f22", skin="efbf9e"), dict(coat="5aa89a", cape="8acfc0", hair="3a2820", skin="8a5538"))


def child(s, k, x, y, z, clip="KiteMaker_Stand", size=1., share=.5):
    how = KIDS[k % len(KIDS)]
    f = one(s, clip, head=1.32, share=share, **how)
    f.age = "boy"
    f.at(x, y, z, size=.66 * size)
    return curls(s, f, how["hair"], 3 + k)
