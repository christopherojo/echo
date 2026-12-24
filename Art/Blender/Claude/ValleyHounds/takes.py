"""Every clip of the Hounds. Run by clips.py; not a script of its own."""
CREEP_SPEED, TUG_SPEED = .9, -1.
creep_feet = slow_gait(CREEP_SPEED, 40, 27, dict(bl=0, fl=.25, br=.5, fr=.75), .10, 50, middle=.04)
tug_feet = slow_gait(TUG_SPEED, 24, 15, dict(bl=0, fr=0, br=.5, fl=.5), .10, 30)
FLAT = dict(BELLY, neck=100., arc=9., head=-88., ears=84., tail=-6.)
LOW = dict(BASE, z=-.42, neck=70., arc=16., head=-34., ears=84., splay=.05, tail=2., tcurl=-4., wind=.35)
HOLDING = dict(BASE, z=-.30, y=-.10, pitch=3., arch=-4., neck=62., arc=10., head=-30., jaw=7., ears=66., splay=.06, tail=24., **every("fwd_", .16, FORE_), **every("fwd_", .10, HIND_))
CROUCH = dict(BASE, z=-.27, y=-.06, pitch=-3., arch=20., neck=30., head=-8., ears=30., tail=20., splay=.02, **every("fwd_", .10, HIND_), **every("fwd_", .05, FORE_))

# How high the game carries a Hound in LeapOff: ground, the other one's back at 16 to 18, over the top, ground again at 35.
BACK_HEIGHT = .72
def leap_height(f):
    if f <= 9 or f >= 35:
        return 0.
    if f <= 16:
        u = (f - 9) / 7
        return BACK_HEIGHT * u + .30 * 4 * u * (1 - u) * .62
    if f <= 18:
        return BACK_HEIGHT
    u = (f - 18) / 17
    return BACK_HEIGHT * (1 - u) + 1.05 * 4 * u * (1 - u)

def bite(side):
    """Out of the run: the head goes away from you, the jaws open, and at 15 it snaps across."""
    def also(f):
        return gallop(f)
    s = side
    return ((0, "line", dict(BASE, **RUNNING)), (8, "inout", dict(nyaw=-24. * s, hyaw=-14. * s, neck=26., head=-14., bend=-10. * s, jaw=10., ears=52.)), (12, "in", dict(nyaw=-10. * s, hyaw=-4. * s, jaw=40., neck=36.)),
            (15, "line", dict(nyaw=58. * s, hyaw=30. * s, hroll=16. * s, neck=52., head=-14., bend=18. * s, twist=6. * s, jaw=34.)), (16, "line", dict(nyaw=62. * s, hyaw=32. * s, jaw=0.)), (19, "out", dict(nyaw=60. * s, hroll=22. * s, jaw=3.)),
            (30, "inout", dict(BASE, **RUNNING)), (36, "line", {})), also

def takes():
    make("Lie", (0, "line", ASLEEP), (80, "line", {}), loop=True, beat=4.5, also=lambda f: both({"arch": 1.6 * sin(2 * pi * f / 80), "neck": .5 * sin(2 * pi * f / 80 - .5), "ear_r": -26 * flick(f, 46, 9), "twag": 9 * flick(f, 14, 14) - 6 * flick(f, 28, 14)}))
    # It lifts its head and looks, puts its weight on its forelegs, and the haunches follow.
    make("Rise", (0, "line", ASLEEP), (9, "inout", dict(neck=34., arc=6., head=-14., ears=-4.)), (14, "line", dict(neck=30.)), (25, "inout", dict(lay=0., z=-.40, pitch=16., arch=10., neck=22., head=2., y=.04, splay=.02, **every("fwd_", .12, FORE_), **every("paw_", 0., FORE_), **every("sh_", 0., FORE_), **every("up_", 0., FORE_), **every("fwd_", .24, HIND_), **every("paw_", -44., HIND_), **every("out_", .04, HIND_))),
         (35, "inout", dict(STAND, z=-.05, y=.03, neck=2., head=-4., tail=14.)), (40, "inout", STAND))
    make("Idle", (0, "line", STAND), (60, "line", {}), loop=True, beat=6., also=lambda f: both(breathe(f), {"nyaw": 11 * flick(f, 8, 26) - 7 * flick(f, 36, 20), "hyaw": 9 * flick(f, 11, 20) - 7 * flick(f, 38, 16), "hroll": 7 * flick(f, 12, 18), "ear_l": 18 * flick(f, 30, 8), "ear_r": 14 * flick(f, 47, 8), "twag": 9 * sin(4 * pi * f / 60)}))
    make("Walk", (0, "line", dict(STAND, z=-.045, neck=18., **every("fwd_", 0.))), (WALK, "line", {}), loop=True, beat=12., also=walk)
    make("Run", (0, "line", dict(BASE, **RUNNING)), (RUN, "line", {}), loop=True, beat=24., also=gallop)
    make("RunLow", (0, "line", dict(BASE, **HERDING)), (RUN, "line", {}), loop=True, beat=24., also=lambda f: gallop(f))
    # Four stiff legs and the haunches almost on the ground; the head comes up last.
    make("Skid", (0, "line", dict(BASE, **RUNNING, fwd_fr=.44, fwd_fl=.30, fwd_br=.44, fwd_bl=.34, arch=18.)), (5, "out", dict(z=-.30, y=-.16, pitch=13., arch=12., neck=8., arc=0., head=6., ears=-6., tail=44., splay=.05, wind=.35, fwd_fr=.50, fwd_fl=.42, fwd_br=.52, fwd_bl=.46, **every("paw_", -24., FORE_), **every("paw_", -40., HIND_))),
         (12, "line", dict(z=-.27, y=-.13, pitch=11.)), (18, "inout", dict(z=-.10, y=0., pitch=-2., arch=8., neck=22., paw_fr=0., paw_fl=0., fwd_fr=.16, fwd_fl=.10, fwd_br=.14, fwd_bl=.20, **every("paw_", -6., HIND_), ears=10., tail=16.)), (24, "inout", STAND))
    # Stock-still, one paw lifted: the line it will run is the line it looks along.
    make("Stare", (0, "line", dict(STAND, z=-.085, y=.035, pitch=-1.5, arch=3., neck=50., arc=8., head=-34., ears=-10., tail=22., tcurl=-10., up_fr=.27, fwd_fr=.13, paw_fr=74., curl_fr=12., fwd_br=-.16, fwd_bl=.02, fwd_fl=.02)), (40, "line", {}), loop=True, beat=9.,
         also=lambda f: {"z": .003 * sin(2 * pi * f / 40), "up_fr": .008 * sin(2 * pi * f / 40 + 1), "tail": 1.5 * sin(2 * pi * f / 40)})
    for name, side in (("Bite", 1), ("BiteLeft", -1)):
        keys, also = bite(side)
        make(name, *keys, beat=20., also=also, contact=dict(contact=[16], strikes=["jaw", "head"], side="right" if side > 0 else "left"))
    make("Flatten", (0, "line", STAND), (3, "out", dict(z=-.01, neck=0., ears=10.)), (11, "in", dict(FLAT, neck=70., arc=10., head=-40.)), (14, "out", dict(arch=-4., neck=88.)), (18, "inout", FLAT), (24, "line", {}))
    make("FlatHold", (0, "line", FLAT), (30, "line", {}), loop=True, also=lambda f: {"arch": 1.4 * sin(2 * pi * f / 30), "ears": 3 * sin(4 * pi * f / 30)})
    make("LeapOff", (0, "line", dict(STAND, z=-.06, neck=24., ears=20.)), (6, "inout", CROUCH), (9, "in", dict(z=.02, y=.04, pitch=24., arch=-12., neck=10., head=4., tail=-14., wind=.7, **every("fwd_", -.30, HIND_), **every("paw_", 46., HIND_), **every("up_", .30, FORE_), **every("fwd_", .24, FORE_), **every("paw_", 70., FORE_))),
         (13, "inout", dict(z=.02, y=0., pitch=6., arch=30., neck=26., **every("air_", 1.), **every("fwd_", .20, FORE_), **every("up_", .16, FORE_), **every("paw_", 40., FORE_), **every("fwd_", .30, HIND_), **every("up_", .22, HIND_), **every("paw_", 10., HIND_))),
         (16, "inout", dict(z=-.24, pitch=4., arch=38., neck=30., **every("air_", 0.), **every("fwd_", -.27, FORE_), **every("up_", 0.), **every("paw_", 16., FORE_), **every("fwd_", .57, HIND_), **every("paw_", -8., HIND_))), (18, "line", dict(z=-.16, pitch=12., arch=16.)),
         (21, "out", dict(z=.03, pitch=20., arch=-16., neck=4., tail=-20., **every("air_", 1.), **every("fwd_", .40, FORE_), **every("up_", .30, FORE_), **every("paw_", 66., FORE_), **every("fwd_", -.48, HIND_), **every("up_", .04, HIND_), **every("paw_", 58., HIND_), **every("curl_", 20.))),
         (28, "inout", dict(pitch=0., arch=-6., neck=20., tail=26., **every("fwd_", .46, FORE_), **every("up_", .12, FORE_), **every("paw_", 6., FORE_), **every("fwd_", -.50, HIND_), **every("up_", .34, HIND_))),
         (34, "inout", dict(pitch=-16., arch=6., neck=2., **every("up_", .0, FORE_), **every("fwd_", .30, FORE_), **every("curl_", 0.), **every("fwd_", -.10, HIND_), **every("up_", .30, HIND_), **every("paw_", 40., HIND_))),
         (35, "line", dict(z=-.10, pitch=-14., wind=.6, **every("air_", 0., FORE_), **every("fwd_", .30, FORE_))), (38, "inout", dict(z=-.19, pitch=-6., arch=30., neck=18., **every("air_", 0., HIND_), **every("fwd_", .56, HIND_), **every("up_", 0., HIND_), **every("paw_", -8., HIND_), **every("fwd_", .02, FORE_), **every("paw_", 20., FORE_))),
         (40, "line", dict(z=-.15, pitch=0., arch=22., wind=.35)), raised=leap_height, contact=dict(pushes_off=[16, 18], lands=[35], height=[round(leap_height(f), 3) for f in range(41)], back_height=BACK_HEIGHT))
    # Both forepaws come down together at 19.
    make("Pounce", (0, "line", dict(STAND, neck=26., ears=20.)), (7, "inout", dict(CROUCH, z=-.30, y=-.12, arch=24., neck=36., head=-14.)), (11, "in", dict(z=.10, y=.02, pitch=27., arch=-8., neck=20., head=8., ears=50., tail=-10., wind=.6, **every("up_", .50, FORE_), **every("fwd_", .24, FORE_), **every("paw_", 84., FORE_), **every("fwd_", -.18, HIND_), **every("paw_", 44., HIND_))),
         (15, "out", dict(z=.24, y=.04, pitch=15., arch=6., neck=34., head=10., jaw=16., **every("air_", 1., HIND_), **every("fwd_", .04, HIND_), **every("up_", .16, HIND_), **every("fwd_", .42, FORE_), **every("up_", .62, FORE_), **every("paw_", 30., FORE_))),
         (19, "in", dict(z=-.20, y=.06, pitch=-15., arch=14., neck=34., head=0., jaw=20., tail=24., wind=.3, **every("fwd_", .40, FORE_), **every("up_", 0., FORE_), **every("paw_", 0., FORE_), **every("fwd_", .16, HIND_), **every("up_", .19, HIND_), **every("paw_", 20., HIND_))),
         (22, "out", dict(z=-.30, pitch=-9., arch=16., neck=44., jaw=6., **every("air_", 0., HIND_), **every("up_", 0., HIND_), **every("fwd_", .34, HIND_), **every("paw_", -10., HIND_))), (30, "inout", dict(STAND, z=-.10, neck=24.)), contact=dict(contact=[19], strikes=["toe_f_r", "toe_f_l"]))
    make("Creep", (0, "line", LOW), (40, "line", {}), loop=True, also=lambda f: both(creep_feet(f), {"z": .012 * cos(4 * pi * f / 40), "roll": 2.5 * sin(2 * pi * f / 40), "bend": 7 * sin(2 * pi * f / 40 + .4), "sh_fr": 10 * sin(2 * pi * f / 40 - .5), "sh_fl": -10 * sin(2 * pi * f / 40 - .5), "neck": 2 * sin(4 * pi * f / 40), "twag": 10 * sin(2 * pi * f / 40)}))
    # The jaws close on it at 11.
    make("Grab", (0, "line", LOW), (4, "out", dict(z=-.46, y=-.10, arch=16., neck=66., head=-26., jaw=8.)), (9, "in", dict(HOLDING, y=.16, z=-.24, pitch=4., arch=-8., neck=58., head=-28., jaw=40., fwd_fr=.26, fwd_fl=.10)), (11, "line", dict(y=.20, jaw=7.)), (14, "out", dict(y=.10, neck=64., hroll=10.)), (20, "inout", HOLDING), contact=dict(contact=[11], strikes=["jaw", "head"]))
    make("Tug", (0, "line", dict(HOLDING, **every("fwd_", 0.))), (24, "line", {}), loop=True, beat=15.,
         also=lambda f: both(tug_feet(f), {"y": -.055 * max(0, sin(2 * pi * f / 12 - .6)) ** .7, "pitch": 5 * max(0, sin(2 * pi * f / 12 - .4)), "neck": -9 * max(0, sin(2 * pi * f / 12 - .5)), "nyaw": 9 * sin(2 * pi * f / 24), "hroll": 15 * sin(2 * pi * f / 24 + .5), "bend": 8 * sin(2 * pi * f / 24 - .4), "arch": 6 * sin(2 * pi * f / 12), "twag": 12 * sin(2 * pi * f / 12), "fwd_fr": .10, "fwd_fl": .10, "fwd_br": .10, "fwd_bl": .10}))
    make("LetGo", (0, "line", HOLDING), (4, "out", dict(jaw=32., neck=40., head=-10., y=-.12, z=-.20, ears=20.)), (8, "inout", dict(jaw=6., up_fr=.14, paw_fr=50., fwd_fr=.10)), (12, "inout", dict(STAND, z=-.06, neck=6., fwd_fl=.12)), (18, "inout", STAND), also=lambda f: shake(f, 6, 18, 12))
    # It sits, breathes in, and lifts its head to the sky; it holds from 36 to 66.
    make("Howl", (0, "line", STAND), (15, "inout", SITTING), (20, "inout", dict(neck=40., head=10., jaw=0.)), (34, "inout", dict(neck=-14., head=-36., jaw=17., ears=50., pitch=48., arch=12., tail=2.)), (66, "line", dict(neck=-17., head=-39.)), (74, "inout", dict(SITTING, neck=26.)), (90, "inout", STAND),
         also=lambda f: {"jaw": 2.4 * sin(f * 1.9) * (36 <= f <= 66), "neck": 1.6 * sin(2 * pi * (f - 36) / 30) * (36 <= f <= 66), "arch": 2 * sin(2 * pi * (f - 36) / 30) * (36 <= f <= 66)}, contact=dict(howls=[36, 66]))
    make("Hurt", (0, "line", STAND), (3, "out", dict(z=-.11, bend=-20., roll=-7., yaw=-5., neck=-4., nyaw=16., head=-12., jaw=18., ears=66., tail=-12., arch=12.)), (7, "inout", dict(bend=-8., jaw=4.)), (14, "inout", STAND))
    # Struck in the right flank while running: it folds round the blow, rolls over once to its left, and scrambles up.
    make("Reel", (0, "line", dict(BASE, **RUNNING, fwd_fr=.30, fwd_fl=.10, fwd_br=.30, fwd_bl=.10)), (3, "out", dict(bend=26., roll=-14., z=-.16, neck=4., head=-20., jaw=26., ears=70., wind=.8, up_fr=.12, up_br=.12)),
         (9, "in", dict(z=-.70, lay=1., roll=-84., pitch=-4., arch=22., bend=6., neck=40., head=10., **every("air_", 1.), **every("fwd_", .16, FORE_), **every("up_", .34, FORE_), **every("paw_", 70., FORE_), **every("fwd_", .22, HIND_), **every("up_", .34, HIND_), **every("paw_", 20., HIND_), wave=4., wind=.15, tail=-10., tcurl=-14.)),
         (15, "line", dict(roll=-180., arch=34., neck=58., pitch=0., jaw=6.)), (21, "line", dict(roll=-270., arch=26.)), (27, "out", {**BELLY, "roll": -360., "neck": 50., "head": -20., "jaw": 8., "ears": 60., "arch": 14.}),
         (32, "inout", dict(neck=30., head=-6., jaw=0.)), (41, "inout", dict(STAND, roll=-360., z=-.16, arch=14., neck=34., splay=.05, ears=40.)), (50, "inout", dict(STAND, roll=-360., z=-.05)), also=lambda f: shake(f, 36, 50, 16), beat=16.)
    # The legs go one after the other; it comes to lie on its left side.
    make("Down", (0, "line", STAND), (5, "out", dict(z=-.12, neck=-8., head=-16., jaw=16., ears=60., roll=5., arch=8.)), (13, "in", dict(z=-.46, pitch=-13., roll=-16., neck=38., head=0., jaw=6., arch=16., fwd_fl=.40, paw_fl=-54., fwd_fr=.44, paw_fr=-30., fwd_bl=.22, fwd_br=.10)),
         (22, "in", dict(FALLEN, neck=2., head=-16., roll=-80.)), (26, "out", dict(roll=-89., neck=12., nyaw=-21.)), (30, "in", dict(FALLEN, neck=28., ears=34.)), (36, "out", FALLEN))
    make("DownLoop", (0, "line", FALLEN), (40, "line", {}), loop=True, beat=9., also=lambda f: both({"arch": 2.4 * sin(2 * pi * f / 40), "neck": 1.6 * sin(2 * pi * f / 40 - .7), "fwd_fr": .025 * flick(f, 12, 8), "paw_fr": 16 * flick(f, 12, 8), "fwd_br": .03 * flick(f, 26, 9), "ear_r": 20 * flick(f, 18, 8)}))
    make("Wake", (0, "line", FALLEN), (8, "inout", dict(neck=-6., head=-14., nyaw=20., ears=0.)), (19, "inout", {**BELLY, "neck": 26., "head": -8.}), (23, "line", {}), (33, "inout", dict(lay=0., z=-.40, pitch=16., arch=10., neck=22., head=2., y=.04, splay=.02, **every("fwd_", .12, FORE_), **every("paw_", 0., FORE_), **every("sh_", 0., FORE_), **every("up_", 0., FORE_), **every("fwd_", .24, HIND_), **every("paw_", -44., HIND_), **every("out_", .04, HIND_))),
         (40, "inout", dict(STAND, z=-.05, neck=4.)), (45, "inout", STAND), also=lambda f: both(shake(f, 33, 45, 13), {"fwd_fl": .16 * flick(f, 7, 14), "fwd_fr": .10 * flick(f, 7, 14)}))
    # It pushes with its nose, twice in a round, and looks whether that helped.
    make("Nudge", (0, "line", dict(STAND, z=-.24, y=.0, pitch=-8., neck=90., arc=2., head=-34., ears=46., tail=-6., fwd_fr=.14, fwd_fl=-.08, fwd_br=-.10, fwd_bl=.08, splay=.03)), (40, "line", {}), loop=True, beat=9.,
         also=lambda f: (lambda push: {"y": .075 * push, "neck": -9 * push + 3 * flick(f, 26, 14), "head": -20 * push, "z": .02 * push, "arch": 5 * push, "ears": -22 * flick(f, 27, 13), "hroll": 13 * flick(f, 27, 13), "twag": 8 * sin(2 * pi * f / 40)})(flick(f, 0, 13) + flick(f, 13, 13)), contact=dict(pushes=[6, 19], part="nose"))
    make("Guard", (0, "line", dict(STAND, z=-.13, neck=40., arc=6., head=-20., splay=.10, ears=-4., tail=30., tcurl=-6., fwd_fr=.16, fwd_fl=.10, fwd_br=-.14, fwd_bl=-.08, sh_fr=6., sh_fl=6.)), (50, "line", {}), loop=True, beat=7.2,
         also=lambda f: {"nyaw": 34 * sin(2 * pi * f / 50), "hyaw": 18 * sin(2 * pi * f / 50 + .35), "bend": 7 * sin(2 * pi * f / 50), "x": .025 * sin(2 * pi * f / 50), "z": .008 * cos(4 * pi * f / 50), "roll": 2 * sin(2 * pi * f / 50), "hroll": 5 * sin(2 * pi * f / 50 + 1), "twag": -8 * sin(2 * pi * f / 50)})
    # The end: A lies with its head on its paws; B lies along its right side and lays its head over A's neck.
    make("RestA", (0, "line", dict(ASLEEP, ears=34., twag=-16.)), (80, "line", {}), loop=True, beat=4.5, also=lambda f: {"arch": 1.8 * sin(2 * pi * f / 80), "ear_r": -14 * flick(f, 50, 9), "neck": .4 * sin(2 * pi * f / 80 - .5)})
    make("RestB", (0, "line", dict(BELLY, bend=-16., nyaw=-50., hyaw=-30., neck=27., arc=8., head=4., hroll=-4., ears=40., twag=14., jaw=-10.)), (80, "line", {}), loop=True, beat=4.5, also=lambda f: {"arch": 1.8 * sin(2 * pi * f / 80 - .9), "neck": .7 * sin(2 * pi * f / 80 - .4), "ear_l": -14 * flick(f, 20, 9)})

FOUND = {}
MUZZLE = on_head(0, .30, -.062)
def reach_of(rig):
    """Where the striking part is at the frames that count, in the clip's own frame: forward, to the right, height."""
    spot = lambda bone, p: rig.pose.bones[bone].matrix @ rig.pose.bones[bone].bone.matrix_local.inverted() @ V(p)
    said = lambda v: dict(forward=round(v.y, 2), right=round(v.x, 2), height=round(v.z, 2))
    for act in MADE:
        c = CONTACT[act.name]
        rig.animation_data.action = act
        for f in c.get("contact", []) + c.get("pushes", []):
            bpy.context.scene.frame_set(f + 1)
            parts = {"jaw": spot("head", MUZZLE), "nose": spot("head", on_head(0, .39, 0)), "toe_f_r": spot("toe_f_r", at_(FORE, "tip", 1)), "toe_f_l": spot("toe_f_l", at_(FORE, "tip", -1))}
            keep = c.get("strikes", [c.get("part")])
            c.setdefault("at", {})[str(f)] = {k: said(v) for k, v in parts.items() if k in keep}
        n = c["frames"]
        path = []
        for f in (range(0, n + 1, max(1, n // 6)) if not c["loop"] else (0, n // 2)):
            bpy.context.scene.frame_set(f + 1)
            path.append(dict(frame=f, **said(spot("heart", CORE))))
        c["heart"] = path

REST_OFFSET = dict(right=.60, forward=-.06, turned_right=0)
def RESULT():
    return dict(units="metres and frames at 30 a second; forward is the way the dog faces, right its right side", rig="50 bones, the same names and rest pose in HoundDawn.fbx and HoundDusk.fbx",
                weak_spot=dict(bone="heart", size="0.48 long, 0.48 high, seen through the hoops on both flanks", material={"HoundDawn": "DA_heart", "HoundDusk": "DU_heart"}, mesh={"HoundDawn": "HoundDawnHeart", "HoundDusk": "HoundDuskHeart"}),
                flames=dict(material="DU_flame", mesh="HoundDuskFlame", say="see-through: draw it without the ink outline and without a shadow; the bright edges in it are DU_echo"),
                shielded=["head", "neck_1", "neck_2", "chest", "body", "rump", "blade_*", "arm_*", "thigh_*"],
                speeds={"Walk": 1.5, "Run": SPEED, "RunLow": SPEED, "Bite": SPEED, "BiteLeft": SPEED, "Creep": CREEP_SPEED, "Tug": TUG_SPEED},
                rest_offset_B_from_A=REST_OFFSET,
                notes=dict(Bite="starts at frame 0 of Run and ends at frame 6 of Run; the same for BiteLeft",
                           LeapOff="the game adds 'height' to the whole dog, frame by frame, and moves it forward; at 16 to 18 its four feet stand bunched within 0.35 m of its own origin on the back of the one in FlatHold, whose back is 0.69 m high under its hair from 0.3 m behind its origin to the origin",
                           RestB="give this one to Dusk: it closes the jaw that hangs open in its rest pose; Dawn takes RestA",
                           Nudge="the fallen one's flank belongs 1.25 m in front of the origin", Down="it falls onto its left side: the right flank with the light is up, 0.42 m above the ground"), clips=CONTACT)
