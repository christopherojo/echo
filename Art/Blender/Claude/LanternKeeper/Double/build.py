"""Claude's double: what turns our own echo guard into its hollow copy (docs/gameplay/menus/20-double.png).

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
Not a creature of its own: an extra mesh for the guard's skeleton, worn over the finished model from ../../EchoGuard. It is laid on the
guard's surface point by point and takes the skin weights of the place it lies on, so it moves with every clip the guard has.
  DB_Hollow  the torn-open breast with the dark inside, and the cracks in mask and hood
  DB_Light   the violet light: in the breast (material DB_heart: where he is open) and in the cracks of mask and hood (DB_cracks)
  DB_Shards  splinters that drift round the breast; they can be left out
Writes EchoDouble.fbx (the guard's skeleton and these three) and EchoDouble.materials.json.
"""
import sys
from pathlib import Path
HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE.parents[1]), str(HERE.parent)]
import toonkit as tk
from keeperkit import *

GUARD = HERE.parents[1] / "EchoGuard" / "EchoGuard.blend"               # only read
rig = tk.start("DB", "a86bff", 20, "EchoGuard/EchoGuard_Animations.fbx")
lights("DB_", ("echo", "heart", "crown_light"))                       # crown_light: here the cracks in mask and hood
with bpy.data.libraries.load(str(GUARD)) as (there, here):
    here.objects = ["EchoGuard", "Greatsword"]
guard, blade = here.objects
VOID, TORN, TORN_LIT, CRACK = lin("150d1f"), lin("cdbcae"), lin("e6d9cb"), lin("2b2226")

# ---- the guard's own surface -------------------------------------------------------------------------------------------------
points = [v.co.copy() for v in guard.data.vertices]
faces = [tuple(p.vertices) for p in guard.data.polygons]
skin = BVHTree.FromPolygons(points, faces)
names = {g.index: g.name for g in guard.vertex_groups}
carried = [{names[g.group]: g.weight for g in v.groups if g.weight > .01} for v in guard.data.vertices]
def on_guard(x, z, out=.0):
    """Straight ahead of the guard, onto whatever is outermost there."""
    p, n, f, _ = skin.ray_cast(V((x, 1.2, z)), V((0, -1, 0)))
    return p + n * out + Y * out * .4, n, f
def as_there(p):
    """The skin weights of the nearest place on the guard."""
    hit, _, f, _ = skin.find_nearest(p)
    near = [(1 / ((points[i] - hit).length + 1e-4), carried[i]) for i in faces[f]]
    whole, w = sum(k for k, _ in near), {}
    for k, c in near:
        for b, v in c.items():
            w[b] = w.get(b, 0) + v * k / whole
    best = sorted(w.items(), key=lambda i: -i[1])[:4]
    s = sum(v for _, v in best)
    return {b: v / s for b, v in best}
H, L, S = part("DB_Hollow"), part("DB_Light"), part("DB_Shards")

# ---- the breast: torn open, dark inside ------------------------------------------------------------------------------------------
MID, HIGH_ = 1.165, .118
def rim(a, r=1.):
    """The edge of the tear at an angle: wide at the breast, a point at the sash."""
    jag = 1 + .10 * sin(a * 3 + .8) + .13 * sin(a * 7 + 2.) + .05 * sin(a * 11)
    return .122 * sin(a) * r * jag * (1 - .46 * clamp(-cos(a))), MID + cos(a) * HIGH_ * r * jag * (1. if cos(a) > 0 else .96)
turns = steps(0, 2 * pi, 32)[:-1]
# One smooth sheet a little ahead of the cloth, so that no fold of it shows through; the middle of it lies furthest back.
front = max(on_guard(*rim(a, r))[0].y for a in turns for r in (0, .5, 1.))
def inside(a, r, out):
    x, z = rim(a, r)
    return V((x, max(on_guard(x, z)[0].y + .010, front - .055 * (abs(x) / .12) ** 1.7 - .020) + out, z))
rows = [[inside(a, r, .004) for a in turns] for r in (1.02, .72, .42, .14)]
for r0, r1 in zip(rows, rows[1:]):
    bm = bmesh.new()
    v0, v1 = [bm.verts.new(p) for p in r0], [bm.verts.new(p) for p in r1]
    for k in range(len(turns)):
        j = (k + 1) % len(turns)
        f = bm.faces.new((v0[k], v0[j], v1[j], v1[k]))
        f.normal_update()
        if f.normal.y < 0:
            f.normal_flip()
    tk.commit(bm, lambda p: VOID * (1 + 1.2 * clamp(noise.noise(p * 14))), as_there, into=H, bevel=0, tone=(1, 1), jitter=0, edge=0, keep=True)
fan(rows[-1], inside(0, 0, .004), Y, VOID * .7, as_there, into=H)
torn_at = 0.
while torn_at < 2 * pi - .12:
    # Rags of the shirt round it: some broad, some narrow, those from above hang into the dark.
    wide = random.uniform(.16, .52)
    a0, a1 = torn_at, min(2 * pi, torn_at + wide)
    a = (a0 + a1) / 2
    long = random.uniform(.10, .30) * (1.25 if cos(a) > .3 else .8)
    r0, r1 = inside(a0, 1.10, .003), inside(a1, 1.10, .003)
    tip = inside(a + random.uniform(-.12, .12), 1.0 - long, random.uniform(.010, .026)) - Z * .012 * (1 + cos(a))
    mid_ = r0.lerp(r1, .5).lerp(tip, .45) + Y * .010
    s_ = (r1 - r0) * .30
    hull([r0, r1, r0 + Y * .007, r1 + Y * .007, mid_ + s_, mid_ - s_, tip], TORN_LIT if random.random() > .4 else TORN, as_there, into=H, bevel=0, tone=(.70, 1.06), jitter=.05)
    torn_at += wide * .86
def split(path, wide, out, tint, into, on, **kw):
    """A crack along a path of (x, z), thin at both ends."""
    line = [on(x, z, out) for x, z in path]
    m = len(line) - 1
    strip(line, [wide * (1 - .8 * abs(2 * i / m - 1) ** 1.5) for i in range(m + 1)], None, tint, as_there, into=into, **kw)
breast = lambda x, z, out: (inside(math.atan2(x / .108, (z - MID) / HIGH_), min(1.05, math.hypot(x / .108, (z - MID) / HIGH_)), out), Y)
for path, wide in ((((-.070, 1.215), (-.036, 1.196), (-.014, 1.204), (.020, 1.178), (.044, 1.192), (.074, 1.232)), .016), (((-.014, 1.204), (-.028, 1.166), (-.006, 1.134), (-.018, 1.096), (.002, 1.066)), .015),
                   (((.020, 1.178), (.034, 1.146), (.022, 1.112)), .010), (((-.028, 1.166), (-.056, 1.150), (-.070, 1.128)), .009), (((-.036, 1.196), (-.044, 1.226), (-.030, 1.252)), .009), (((.044, 1.192), (.040, 1.222), (.052, 1.256)), .008), (((-.006, 1.134), (.016, 1.124), (.040, 1.086)), .008)):
    split(path, wide, .0085, GLOW, L, breast, **lit("heart"))
for x, z, r in ((-.040, 1.180, .012), (.052, 1.160, .010), (.010, 1.232, .009), (-.012, 1.082, .009), (.030, 1.200, .008)):
    # Splinters that still stick in it.
    c = breast(x, z, .012)[0]
    t = random.uniform(-.6, .6)
    hull([c + V((sin(t), 0, cos(t))) * r * 2., c - V((sin(t), 0, cos(t))) * r * 1.4, c + V((cos(t), 0, -sin(t))) * r * .7, c - V((cos(t), 0, -sin(t))) * r * .7, c + Y * r * .8], GLOW, as_there, into=L, **{**lit("heart"), "bevel": 0})

# ---- mask and hood: broken like the king's crown ------------------------------------------------------------------------------------
face_on = lambda x, z, out: on_guard(x, z, out)[:2]
def finer(path, n=3):
    return [(p.x, p.z) for p in spline([(x, 0, z) for x, z in path], n)]
MASK_CRACKS = ((((.010, 1.640), (.018, 1.612), (.006, 1.590), (.026, 1.566), (.020, 1.540), (.040, 1.516), (.034, 1.486), (.048, 1.462)), .0100), (((.026, 1.566), (.058, 1.574), (.084, 1.560)), .0070),
               (((-.074, 1.500), (-.052, 1.484), (-.056, 1.462), (-.030, 1.444)), .0066))
HOOD_CRACKS = ((((.000, 1.722), (.012, 1.708), (-.004, 1.694), (.010, 1.682)), .0085), (((.012, 1.708), (.040, 1.700), (.060, 1.686)), .0060), (((-.004, 1.694), (-.030, 1.690), (-.046, 1.674)), .0060))
for path, wide in MASK_CRACKS + HOOD_CRACKS:
    split(path, wide * 1.7, .0044, CRACK * .8, H, face_on)
    split(path, wide * .8, .0060, GLOW, L, face_on, **lit("crown_light"))
for rim_, c in ((((.058, 1.574), (.086, 1.562), (.082, 1.590), (.066, 1.604)), (.074, 1.582)), (((-.074, 1.500), (-.052, 1.484), (-.062, 1.462), (-.080, 1.478)), (-.068, 1.482))):
    # Two pieces of the mask that are gone.
    fan([face_on(x, z, .0050)[0] for x, z in rim_], face_on(*c, .0050)[0], Y, VOID, as_there, into=H)

# ---- splinters in the air ----------------------------------------------------------------------------------------------------------------
for k in range(11):
    a = random.uniform(0, 2 * pi)
    x, z = sin(a) * random.uniform(.10, .19), MID + cos(a) * random.uniform(.05, .15)
    c = V((x, front + random.uniform(.03, .12), z))
    t, r = random.uniform(-1, 1), random.uniform(.006, .013)
    u, w = V((sin(t), .2, cos(t))).normalized(), V((cos(t), 0, -sin(t)))
    hull([c + u * r * 2.2, c - u * r * 1.7, c + w * r * .8, c - w * r * .8, c + Y * r * .8, c - Y * r * .8], GLOW, lambda p: as_there(V((clamp(p.x, -.08, .08), .1, 1.2))), into=S, **{**lit("echo"), "bevel": 0})

# ---- out with it --------------------------------------------------------------------------------------------------------------------------
bpy.data.materials["DB_crown_light"].name = "DB_cracks"
own(H, "hollow", "DB_")
made = finish_parts(HERE, "EchoDouble", rig, PARTS)
if PREVIEW:
    # The guard under it, as the game has him, with violet eyes.
    for o in (guard, blade):
        bpy.context.scene.collection.objects.link(o)
        for m in [m for m in o.modifiers if m.type == "ARMATURE"]:
            o.modifiers.remove(m)
        for k, slot in enumerate(o.data.materials):
            o.data.materials[k] = tk._m["glow_echo" if "echo" in slot.name else "painted"]
    guard.parent = rig
    guard.modifiers.new("Armature", "ARMATURE").object = rig
    rest(rig)
    blade.parent, blade.parent_type, blade.parent_bone = rig, "BONE", "hand_r"
    bpy.context.view_layer.update()
    blade.matrix_world = Matrix()
    view = Look(rig, {**made, "guard": guard, "blade": blade}, (900, 900), .004)
    for name, clip, frame, yaw, focus, scale, lift in (("d_front", "Guard_Idle", 10, 0, (0, 0, 1.25), 1.15, .05), ("d_side", "Guard_Idle", 10, 40, (0, 0, 1.25), 1.15, .05), ("d_slash", "Slash1", 9, 20, (0, .1, .95), 2.5, .12),
                                                       ("d_far", "Guard_Idle", 10, -30, (0, 0, .90), 2.1, .30), ("d_run", "Jog_Fwd_Loop", 8, 25, (0, 0, .90), 2.1, .12), ("d_heavy", "Slash1", 16, -20, (0, .1, .95), 2.5, .12)):
        view.pose(clip, frame)
        view.shot(name, yaw, focus, scale, lift)
    # On the hall's pale floor, pixel for pixel as the game sees it at 1080 lines; the second time dyed as DYE says.
    DYE = lin("a596b8")
    bpy.ops.mesh.primitive_plane_add(size=90)
    m = bpy.data.materials.new("Floor")
    m.use_nodes = True
    m.node_tree.nodes.clear()
    glow, end = m.node_tree.nodes.new("ShaderNodeEmission"), m.node_tree.nodes.new("ShaderNodeOutputMaterial")
    glow.inputs[0].default_value = (*lin("d3ccc9"), 1)
    m.node_tree.links.new(glow.outputs[0], end.inputs[0])
    bpy.context.object.data.materials.append(m)
    for name, clip, frame, yaw in (("d_g1", "Guard_Idle", 10, 15), ("d_g2", "Guard_Idle", 10, 15), ("d_g3", "Slash1", 14, 30), ("d_g4", "Jog_Fwd_Loop", 8, 40)):
        if name == "d_g2":
            for o in (guard, blade, made["DB_Hollow"]):
                for c in o.data.color_attributes["Shade"].data:
                    c.color = (c.color[0] * DYE.x, c.color[1] * DYE.y, c.color[2] * DYE.z, 1)
            view.size(900, 900)
            view.pose("Guard_Idle", 10)
            view.shot("d_dyed", 25, (0, 0, .95), 2.1, .12)
        view.size(400, 360)
        view.pose(clip, frame)
        view.game(name, yaw, fov=2 * math.degrees(math.atan(math.tan(radians(20)) * 360 / 1080)))
