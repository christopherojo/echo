"""Claude's archers for the War Front: what a remembered soldier needs to shoot across the road.

They are the bodies of Soldiers (FrontGold, FrontTide) without spear and shield, on the same skeleton. Blender 4.2, background:
  blender -b --python-exit-code 1 -P build.py -- [preview <folder>]
Writes FrontArcher_Animations.fbx, FrontBow.fbx and FrontArrow.fbx (greys: the game's memory material gives them colour):
  Rest   2 s loop  bow down, an arrow on the string
  Draw   0.9 s     the bow comes up and the string goes back to the cheek; held at the end
  Loose  0.5 s     the hand flies open behind the ear, the bow arm kicks and sinks back to Rest
The game holds the bow in the left hand and the arrow in the right by itself. Blender's +Y is the way they shoot.
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from posekit import *

ROOT = Path(__file__).resolve().parent
rig = start("SD", "f0c060", 21, "Soldiers/Soldier_Animations.fbx")
rig.animation_data.action = None
for a in list(bpy.data.actions):
    bpy.data.actions.remove(a)
rest(rig)
attach(rig)

# The left hand holds the bow upright, the right the string: its "shaft" stands upright too, knuckles forward.
HOLD = dict(knuckles=(.10, 1., .06), thumb=(.0, -.12, 1.), curl=78., aim=(0., .10, 1.), palm=(-.25, 1., 0.), hold=0., fist=.92)
REST_POSE = dict(HOLD, free=(-.080, .400, .980), grip=(.060, .190, 1.000), lean=6., twist=38., look=-10., nod=5., z=-.030,
                 left=(-.02, .150, 0., 12., 0.), right=(.06, -.120, 0., -52., 0.), cape=8., flow=3.)
FULL = dict(free=(-.060, .640, 1.360), grip=(.105, -.050, 1.435), lean=-3., twist=62., look=-6., nod=0., z=-.055, shrug=3., cape=12.)
rests = keyed((0, "line", REST_POSE), (30, "inout", dict(z=-.038, lean=8., shrug=2., wave=.5)), (60, "inout", dict(REST_POSE, shrug=0., wave=1.)))
draw = keyed(
    (0, "line", REST_POSE),
    # Up first, both hands together, then the string goes back.
    (9, "inout", dict(free=(-.070, .600, 1.330), grip=(.020, .400, 1.350), lean=2., twist=46., z=-.035, nod=0.)),
    (21, "out", FULL),
    (27, "line", dict(z=-.060, grip=(.108, -.062, 1.436))))
loose = keyed(
    (0, "line", dict(REST_POSE, **FULL)),
    (2, "out", dict(grip=(.230, -.200, 1.420), fist=.2, free=(-.090, .650, 1.330), lean=-7., cape=20.)),
    (6, "inout", dict(z=-.045, free=(-.080, .600, 1.250), cape=10.)),
    (15, "inout", dict(REST_POSE, shrug=0.)))
clip("Rest", 60, lambda f: solve(rests(f)))
clip("Draw", 27, lambda f: solve(draw(f)))
clip("Loose", 15, lambda f: solve(loose(f)))
rig.animation_data.action = None
rest(rig)

# ---- bow and arrow ----------------------------------------------------------------------------------------------------
grey = lambda k: V((k, k, k))
def bend(z):
    """How far the stave stands behind its grip at a height: back toward the archer, the tips curling away again."""
    t = abs(z) / .74
    return -.030 - .235 * t ** 1.7 + .095 * max(0., t - .78) / .22
BOW, ARROW = [], []
heights = [-.74 + 1.48 * k / 16 for k in range(17)]
rings([[V((cos(q) * r * .80, bend(z) + sin(q) * r, z)) for q in [2 * pi * j / 6 for j in range(6)]] for z, r in ((z, .023 - .012 * (abs(z) / .74) ** 1.5) for z in heights)], grey(.80), None, into=BOW, bevel=0)
hull([V((sx * .021, y, z)) for sx in (-1, 1) for y in (-.055, .004) for z in (-.075, .075)], grey(.45), None, into=BOW, bevel=.006)
for s in (-1, 1):
    rings([[V((cos(q) * .021, bend(z) + sin(q) * .024, z)) for q in [2 * pi * j / 6 for j in range(6)]] for z in (s * .30, s * .335)][::s], grey(1.), None, into=BOW, bevel=.002)
def spool(y0, y1, r0, r1, k):
    hull([V((cos(a) * r, y, sin(a) * r)) for y, r in ((y0, r0), (y1, r1)) for a in [2 * pi * j / 6 for j in range(6)]], grey(k), None, into=ARROW, bevel=0)
# Its nock lies at the origin. Thicker than life: it has to be seen from the camera.
spool(0., .80, .012, .012, .75)
hull([V(p) for p in ((.0, .98, .0), (.040, .80, .0), (-.040, .80, .0), (0, .80, .024), (0, .80, -.024), (0, .75, .010), (0, .75, -.010))], grey(1.), None, into=ARROW, bevel=0)
for a in (pi / 2, pi / 2 + 2 * pi / 3, pi / 2 + 4 * pi / 3):
    d, n = V((cos(a), 0, sin(a))), V((-sin(a), 0, cos(a)))
    hull([V((0, y, 0)) + d * r + n * t for y, r in ((.03, .010), (.24, .010), (.05, .060), (.17, .052)) for t in (-.004, .004)], grey(.95), None, into=ARROW, bevel=0)
bow, arrow = joined(BOW, "Bow"), joined(ARROW, "Arrow")

def export(path, objects, bake, kinds):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True, object_types=kinds, apply_scale_options="FBX_SCALE_ALL",
                             add_leaf_bones=False, bake_anim=bake, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
                             bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0., mesh_smooth_type="FACE", colors_type="LINEAR",
                             use_armature_deform_only=False, primary_bone_axis="Y", secondary_bone_axis="X")
export(ROOT / "FrontArcher_Animations.fbx", [rig], True, {"ARMATURE"})
export(ROOT / "FrontBow.fbx", [bow], False, {"MESH"})
export(ROOT / "FrontArrow.fbx", [arrow], False, {"MESH"})
print("ARCHER tris", [sum(len(p.vertices) - 2 for p in o.data.polygons) for o in (bow, arrow)])

if PREVIEW:
    acts = {a.name: a for a in bpy.data.actions}
    known = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=str(ROOT.parent / "Soldiers/FrontGold.fbx"))
    new = [o for o in bpy.data.objects if o not in known]
    man = next(o for o in new if o.type == "ARMATURE")
    next(o for o in new if o.name.startswith("Spear")).hide_render = True
    man.animation_data_create()
    sc = bpy.context.scene
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.color_type, sc.display.shading.show_cavity = "VERTEX", True
    sc.render.resolution_x = sc.render.resolution_y = 460
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    sc.collection.objects.link(cam)
    sc.camera, cam.data.type, cam.data.ortho_scale = cam, "ORTHO", 2.6
    for name, f in (("Rest", 1), ("Draw", 6), ("Draw", 10), ("Draw", 16), ("Draw", 28), ("Loose", 3), ("Loose", 8)):
        man.animation_data.action = acts[name]
        man.pose.bones["shield"].scale = (0.001,) * 3
        sc.frame_set(f)
        man.pose.bones["shield"].scale = (0.001,) * 3
        bpy.context.view_layer.update()
        at = lambda b: man.matrix_world @ man.pose.bones[b].tail.lerp(man.pose.bones[b].head, 0.)
        lh, rh = at("hand_l"), at("hand_r")
        print("HANDS", name, f, [round(x, 3) for x in lh], [round(x, 3) for x in rh])
        d = (lh - rh)
        aim = V((0, 1, 0)) if name != "Rest" else d.normalized()
        bow.location, bow.rotation_mode = lh, "QUATERNION"
        bow.rotation_quaternion = aim.to_track_quat("Y", "Z")
        arrow.location, arrow.rotation_mode, arrow.rotation_quaternion = rh, "QUATERNION", d.to_track_quat("Y", "Z")
        arrow.hide_render = name == "Loose"
        for tag_, v in (("side", V((1, .15, .2))), ("top", V((.55, -.8, .75)))):
            v = v.normalized()
            cam.location, cam.rotation_euler = V((0, .15, .95)) + v * 8, (-v).to_track_quat("-Z", "Y").to_euler()
            sc.render.filepath = str(PREVIEW / f"{tag_}_{name}_{f:02d}.png")
            bpy.ops.render.render(write_still=True)
