"""Stand-ins for what the game puts there itself: only for the pictures, never exported. Run by pictures.py."""
props = {}
def prop(name, build):
    """build(into) makes parts round 0 with +Y the thing's long side and +Z its face."""
    parts = []
    build(parts)
    props[name] = o = joined(parts, "Prop_" + name)
    o.vertex_groups.clear()
    o.hide_render = True
    return o
_raw = lambda into: dict(into=into, bevel=0)
def kite_(into):
    kw = _raw(into)
    tips = [V((0, .285, 0)), V((.23, .06, 0)), V((0, -.295, 0)), V((-.23, .06, 0))]
    for i in range(4):
        hull([tips[i], tips[(i + 1) % 4], V((0, .045, .012)), V((0, .045, -.004))], CREAM * (1 if i % 2 else .92), None, **kw)
    for k in range(5):
        a = pi / 2 + k * 2 * pi / 5
        hull([V((cos(a) * .07, .045 + sin(a) * .07, .016)) + V((cos(b) * .042, sin(b) * .042, h)) for b in steps(0, 2 * pi, 7)[:-1] for h in (0, .004)], lin("c07a84"), None, **kw)
    tube([tips[0], tips[2]], (.006, .006), lin("8a6440"), None, n=5, **kw); tube([tips[1], tips[3]], (.005, .005), lin("8a6440"), None, n=5, **kw)
    for k, (dx, tint) in enumerate(((-.03, "c07a84"), (.02, "e0d3c4"), (.05, "a86a80"))):
        tatter([V((dx * t * 2 + .03 * sin(t * 5 + k), -.295 - .34 * t, .01 * k)) for t in steps(0, 1, 6)], .035, lin(tint), None, (1, 0, 0), into=into)
def cloth_(into):
    rows = [[(V((x, -h, .012 * sin(x * 22 + h * 5))), Z) for x in steps(-.21, .21, 8)] for h in steps(0, .46, 6)]
    sheet(rows, CREAM * 1.05, None, .004, False, into=into)
def loaf_(into):
    lathe((0, 0, .065), Y, ((-.19, .02), (-.16, .06), (-.08, .085), (.08, .085), (.16, .06), (.19, .02)), lin("c08a52"), None, 12, into=into)
    for y in (-.08, 0, .08):
        hull([V((x, y + e + x * .3, .148 - abs(x) * .25)) for x in (-.05, .05) for e in (-.008, .008)] + [V((0, y, .156))], lin("f0d5a4"), None, **_raw(into))
def crank_(into):
    g = GOLD * .8
    tube([V((0, .22, 0)), V((0, -.02, 0))], (.022, .022), lin("8a6440"), None, n=8, **_raw(into))
prop("kite", kite_); prop("cloth", cloth_); prop("loaf", loaf_); prop("grip", crank_)
def box_(name, a, b, tint):
    return prop(name, lambda into: hull([V((x, y, z)) for x in (a[0], b[0]) for y in (a[1], b[1]) for z in (a[2], b[2])], tint, None, **_raw(into)))
STONE = lin("a497a8")
CARRIED = {"KiteMaker": ("kite", "hold_l"), "Washer": ("cloth", "hold_r"), "Baker": ("loaf", "hold_r"), "Miller": ("grip", "hold_r")}[WHO]
ALWAYS = []
if WHO == "KiteMaker":
    box_("wall", (-.9, -.62, 0), (.9, -.10, .50), STONE)
    STAGE = {"TieTail": ["wall"], "LookUp": ["wall"]}
elif WHO == "Washer":
    prop("line", lambda into: tube([V((-1.2, .20, 2.10)), V((1.2, .20, 2.10))], (.008, .008), lin("6b5a50"), None, n=5, **_raw(into)))
    bin_ = lambda c, r, h: (lambda into: lathe(V(c), Z, ((0, r * .80), (h * .5, r * .95), (h, r), (h, r * .86), (h * .8, r * .82)), lin("8a6440"), None, 14, into=into))
    prop("basket", bin_((.300, .400, 0), .27, .42)); prop("seat", bin_((0, -.36, 0), .30, .42))
    STAGE = {"ReachLine": ["basket"], "HangUp": ["basket", "line"], "HoldLine": ["basket", "line"], "Rest": ["seat"]}
elif WHO == "Miller":
    box_("block", (-.55, .95, 0), (.95, 1.6, 1.6), STONE); box_("behind", (-.6, -.95, 0), (.6, -.32, 1.6), STONE)
    prop("arm", lambda into: (tube([V((0, .60, 0)), V((0, 0, 0)), V((0, 0, .45)), ], (.03, .03, .03), GOLD, None, n=6, **_raw(into))))
    STAGE = {"ReachCrank": ["block"], "TurnCrank": ["block", "arm"], "Rest": ["behind"]}
else:
    box_("table", (-.9, .36, .49), (.9, 1.46, .57), lin("9a7450")); box_("bench", (-.9, -1.2, .49), (.9, -.12, .57), lin("9a7450"))
    STAGE = {"OfferBread": ["table"], "Give": ["table"], "Rest": ["bench"]}
_bone = CARRIED[1]
_q = SIDE_[_bone[-1]]
_y, _z = m_(THUMB, _q), m_(ALONG, _q)
_y, _z = (_y.normalized(), (_z - _y * _z.dot(_y)).normalized())
SEAT_OF_THING = move(m_(GRIP, _q)) @ Matrix((_y.cross(_z), _y, _z)).transposed().to_4x4()
def set_stage(clip, f):
    for o in props.values():
        o.hide_render = True
    for n in STAGE.get(clip, []):
        props[n].hide_render = False
    if clip in ("TurnHead", "Fade") or (WHO == "Washer" and clip in ("Rest", "HoldLine")) or (WHO == "Miller" and clip != "TurnCrank") or (WHO == "Baker" and clip == "Rest"):
        return
    o = props[CARRIED[0]]
    o.hide_render = False
    o.matrix_world = TRACK[clip][f][_bone] @ SEAT_OF_THING
    if clip == "TurnCrank":
        props["arm"].matrix_world = move(HUB + V((0, .20, 0))) @ Matrix.Rotation(2 * pi * f / 60, 4, "Y")
