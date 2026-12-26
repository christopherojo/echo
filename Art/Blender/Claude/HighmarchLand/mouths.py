"""The two mouths of Highmarch's winch cave, apart from the land so that build.py need not run again. They stand on the land that
is saved in HighmarchLand.blend, so run build.py first after the ground there has changed.
Blender 4.2, background:  blender -b --python-exit-code 1 -P mouths.py [-- preview <folder>]

  HM_MouthRock  seen from outside: a rough ring of the mountain's own rock round each mouth
  HM_MouthDeep  seen from outside: what lies behind it, a passage that runs into the dark (Echo/Cave: nothing but its own colour)
  HM_MouthIn    seen from inside: the rock on both sides of the ways out
Coordinates are Unity's own, as in build.py: every module is placed at the origin.
"""
import json
import sys
from pathlib import Path
ROOT = Path(__file__).resolve().parent
for folder in (ROOT, ROOT.parent):
    sys.path.insert(0, str(folder))
from highland import *

random.seed(107)
bpy.ops.wm.open_mainfile(filepath=str(ROOT / "HighmarchLand.blend"))
land = bpy.data.objects["HM_Land"]
mats = {n: bpy.data.materials.get("HM_" + n) or material("HM_" + n, "ffffff") for n in ("painted", "dark")}
frames, deep, within = Module("HM_MouthRock", mats["painted"]), Module("HM_MouthDeep", mats["dark"]), Module("HM_MouthIn", mats["painted"])
PLACES = json.loads((ROOT / "FBX" / "places.json").read_text())
SOUTH, BACK = V(PLACES["mouth"]["at"]), V(PLACES["back"]["at"])
NIGHT = lin("0a1120")

def floor(x, z, fallback):
    """The land's height there; the caves' roof is not part of it."""
    hit, at, _, _ = land.ray_cast(land.matrix_world.inverted() @ V((-x, -z, fallback + 2.4)), land.matrix_world.inverted().to_3x3() @ V((0, 0, -1)))
    return (land.matrix_world @ at).z if hit else fallback

def crag(module, at, size, yaw=0., pitch=0., roll=0., tint=None, snow=0., n=15):
    put, points = frame(at, yaw, pitch, roll), []
    for _ in range(n):
        d = V([random.gauss(0, 1) for _ in range(3)]).normalized()
        p = V([math.copysign(abs(c) ** .5, c) for c in d]) * random.uniform(.84, 1.06)
        points.append(put(V((p.x * size[0] / 2, p.y * size[1] / 2, p.z * size[2] / 2))))
    hull(module, points, tint or random.choice(CRAG).lerp(DEEP, random.uniform(.05, .4)), bevel=.07, ao=.3, jitter=.06, edge=.12)
    if snow:
        lump(module, V(at) + V((0, size[1] * .46, 0)), snow, SNOW, squash=.4, n=10, bevel=0, ao=.1)

def passage(mouth, into, wide, tall, long, step=.45, around=12, narrow=.62, shift=0.):
    """A tube of rough rock from the mouth, walked along `into`, whose light is gone after a few steps. It narrows, and may bend aside."""
    side = V((into.z, 0, -into.x))
    rings = []
    count = int(math.ceil(long / step))
    for i in range(count + 1):
        depth, ring = long * i / count, []
        close = 1 - (1 - narrow) * min(1, depth / 1.3)
        for k in range(around + 1):
            turn = pi * k / around
            grow = 0. if i == 0 else random.uniform(-.05, .22)
            x = -math.copysign(abs(cos(turn)) ** .55, cos(turn)) * (wide / 2 * close + grow) + shift * (1 - close) / (1 - narrow)
            y = 0. if k in (0, around) else sin(turn) ** .75 * (tall * (.5 + .5 * close) + grow)
            p = mouth + into * (depth + (0 if k in (0, around) or i == 0 else random.uniform(-.25, .25))) + side * x
            ring.append(V((p.x, mouth.y + y - (.4 if k in (0, around) else 0), p.z)))
        rings.append(ring)
    light = lambda depth: (1 - clamp(depth / 2.3) ** 2 * (3 - 2 * clamp(depth / 2.3))) ** 1.5 * .8
    stone_ = [lin("5c6078"), lin("6b6a80"), lin("4d5470")]
    for i in range(count):
        near, far = light(long * i / count), light(long * (i + 1) / count)
        for k in range(around):
            tint = random.choice(stone_) * random.uniform(.6, 1.)
            a, b, c, d = rings[i][k], rings[i][k + 1], rings[i + 1][k + 1], rings[i + 1][k]
            f = [0, 1, 2, 3]
            centre = (a + b + c + d) / 4
            if (c - a).cross(d - b).dot(mouth + into * (long * (i + .5) / count) + V((0, tall * .4, 0)) - centre) < 0:
                f = f[::-1]
            shade = [NIGHT.lerp(tint, near) * (.25 + .75 * near)] * 2 + [NIGHT.lerp(tint, far) * (.05 + .95 * far)] * 2
            deep.add([a, b, c, d], [f], [[shade[j] for j in f]])
        # The floor lies on the land where there is any, a finger above it.
        cells = 5
        for k in range(cells):
            spots = []
            for along, across_ in ((i, k), (i, k + 1), (i + 1, k + 1), (i + 1, k)):
                p = mouth + into * (long * along / count) + side * ((across_ / cells - .5) * (wide + .9))
                spots.append(V((p.x, max(floor(p.x, p.z, mouth.y), mouth.y - 3) + .04, p.z)))
            tint = random.choice([lin("54749f"), lin("4d6c98")])
            lit = [tint * near ** .8, tint * near ** .8, tint * far, tint * far]
            f = [0, 1, 2, 3] if (spots[2] - spots[0]).cross(spots[3] - spots[1]).y > 0 else [3, 2, 1, 0]
            deep.add(spots, [f], [[lit[j] for j in f]])
    last = rings[-1]
    for k in range(1, around):
        deep.add([last[0], last[k], last[k + 1]], [[0, 1, 2], [2, 1, 0]], [V((0, 0, 0)), V((0, 0, 0))])

def ring_of_rock(module, mouth, into, wide, tall, thick, snowy=True):
    """Boulders that lean together over the mouth: broad feet, a jagged brow."""
    side = V((into.z, 0, -into.x))
    yaw = degrees(math.atan2(into.x, into.z))
    for e in (-1, 1):
        for k, (y, out, size) in enumerate(((.5, .75, 1.7), (1.55, .6, 1.5), (2.5, .42, 1.35), (3.2, .1, 1.25))):
            at = mouth + side * (e * (wide / 2 + out + random.uniform(-.06, .06))) - into * (.15 + .1 * (k % 2)) + V((0, y * tall / 3.6, 0))
            crag(module, at, (size, 1.55 * tall / 3.6, thick * random.uniform(.85, 1.1)), yaw + random.uniform(-14, 14), random.uniform(-6, 6), e * (4 + 5 * k), snow=0)
    for k, u in enumerate(np.linspace(-1, 1, 5)):
        at = mouth + side * (u * wide * .52) - into * (.25 - .2 * abs(u)) + V((0, tall + .62 - .42 * abs(u) + random.uniform(-.08, .12), 0))
        crag(module, at, (1.45, 1.35, thick * random.uniform(.9, 1.15)), yaw + random.uniform(-10, 10), random.uniform(-8, 8), -u * 16, snow=.62 if snowy else 0)
    # Teeth of rock and ice under the brow.
    for u in np.linspace(-.8, .8, 9):
        at = mouth + side * (u * wide / 2) - into * random.uniform(.2, .55) + V((0, tall * (1 - .22 * u * u) + .1, 0))
        tube(module, at - V((0, random.uniform(.3, .95), 0)), at + V((0, .15, 0)), .012, random.uniform(.06, .12), random.choice(ICE), n=6, bevel=0, ao=0)

NORTH_ = V((0, 0, 1))
at = V((SOUTH.x, SOUTH.y, SOUTH.z - .25))
ring_of_rock(frames, at, NORTH_, 4., 3.55, 1.5)
for x, y, w in ((-3.1, 5.6, 2.2), (-1.2, 5.5, 1.9), (.9, 5.6, 2.1), (2.8, 5.3, 2.)):
    crag(frames, (SOUTH.x + x, SOUTH.y + y, SOUTH.z + .55), (w, 2.2, 1.6), random.uniform(-10, 10), roll=random.uniform(-8, 8))
passage(at + V((0, 0, .1)), NORTH_, 4.3, 3.6, 2.6, shift=-.55)

# The camera looks north and this one opens east, so it is turned a little toward the south for the dark in it to be seen.
turned = V((-.76, 0, .65))
at = V((BACK.x + .1, BACK.y, BACK.z + .5))
ring_of_rock(frames, at, turned, 4.5, 3.4, 1.2)
passage(at + turned * .1, turned, 4.8, 3.45, 2.6, narrow=.8)

# ---- from inside -------------------------------------------------------------------------------------------------------------------------------

DARKS = [lin(h) for h in ("3d4361", "474c69", "343a58")]
def flank(at, size, yaw, roll=0.):
    crag(within, at, size, yaw, roll=roll, tint=random.choice(DARKS))

# The south mouth is in front of the camera's feet, so its rock stays low there.
for e in (-1, 1):
    for k, (z, tall) in enumerate(((.3, 2.3), (-1.1, 1.9), (-2.4, 1.4))):
        x = SOUTH.x + e * (2.75 + .12 * k)
        flank((x, floor(x, SOUTH.z + z, SOUTH.y) + tall * .32, SOUTH.z + z), (1.7, tall, 1.6), random.uniform(-15, 15), e * 6)
for k, (z, tall) in enumerate(((2.75, 4.6), (3.6, 5.6))):                                  # north of the back door: tall, leaning over the way
    flank((BACK.x + .1 + .5 * k, BACK.y + tall * .38, BACK.z + z), (2.2, tall, 1.7), random.uniform(-12, 12), 4)
flank((BACK.x + .1, BACK.y + 4.5, BACK.z + 1.7), (1.9, 1.4, 2.8), 0, 5)
for x, tall in ((.2, 1.5), (-1.3, 1.1)):                                                   # south of it: low, or it would hide them
    z = BACK.z - 3.1
    flank((BACK.x + x, floor(BACK.x + x, z, BACK.y) + tall * .3, z), (1.7, tall, 1.3), random.uniform(-15, 15))

modules = [frames, deep, within]
print("[mouths]", {m.name: m.tris() for m in modules})
export(ROOT / "FBX", modules)

if "preview" in sys.argv:
    out = Path(sys.argv[sys.argv.index("preview") + 1])
    out.mkdir(parents=True, exist_ok=True)
    objects = bpy.data.objects
    painted = [m for m in bpy.data.materials if m.name.startswith("HM_") and m.name not in ("HM_dark", "HM_glow")]
    preview(out, painted, material("none", "4a9aa4"), [])
    for n in ("dark", "glow", "sky", "light"):
        m = bpy.data.materials["HM_" + n]
        m.use_nodes, m.use_backface_culling = True, True
        nt = m.node_tree
        nt.nodes.clear()
        colour, emit, end = nt.nodes.new("ShaderNodeVertexColor"), nt.nodes.new("ShaderNodeEmission"), nt.nodes.new("ShaderNodeOutputMaterial")
        nt.links.new(colour.outputs[0], emit.inputs[0]); nt.links.new(emit.outputs[0], end.inputs[0])
    for light in bpy.data.lights:
        light.energy = 3.
    scene, cam = bpy.context.scene, bpy.context.scene.camera
    cam.data.clip_end = 2000
    scene.render.resolution_x, scene.render.resolution_y = 960, 540
    for name, x, y, z, pitch, back in (("south", -2.4, 14.4, 67.6, 50, 16), ("back", -2.4, 14, 105, 50, 16), ("south-low", -2.4, 15.5, 68, 24, 12), ("back-low", -1.4, 15, 106, 26, 12), ("in-south", -4, 14, 72, 50, 17), ("in-back", -10, 12.5, 106.5, 50, 17)):
        inside = name.startswith("in-")
        for n in objects.keys():
            if n in ("HM_CaveTop", "HM_MouthRock", "HM_MouthDeep", "HM_Day", "HM_MouthIn"):
                objects[n].hide_render = inside != (n in ("HM_Day", "HM_MouthIn"))
        a = radians(pitch)
        cam.location = V((-x, -z, y)) + V((0, cos(a), sin(a))) * back
        cam.rotation_euler = (radians(90) - a, 0, pi)
        scene.render.filepath = str(out / f"mouth-{name}.png")
        bpy.ops.render.render(write_still=True)
