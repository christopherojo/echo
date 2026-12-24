"""What the Lantern Keeper needs beyond the shared tools: parts that can be shown or hidden, three lights, hair, and cloth that hangs.

The shared toonkit and foekit are used as they are. finish_parts() is toonkit's finish() for more than two meshes on one rig.
"""
import sys
from pathlib import Path
_here = Path(__file__).resolve().parent
sys.path[:0] = [str(_here), str(_here.parent), str(_here.parent / "HighmarchFoes"), str(_here.parent / "FenlightFoes")]
import toonkit as tk
from fenkit import *

# ---- lights: name -> colour, strength, alpha -------------------------------------------------------------------------------
LIGHTS = {"echo": ("a86bff", 2.4, 1.), "shred": ("7440d6", 1.5, .78),
          "heart": ("b57cff", 2.6, 1.), "heart_warm": ("ffc56a", 2.2, 1.),                      # where to hit him: the lamp on his breast and the cracks round it
          "lamp": ("a86bff", 2.4, 1.), "lamp_warm": ("ffc56a", 2.2, 1.), "ghost": ("eadcff", 2.8, 1.), "flame": ("fff3cf", 2.8, 1.),   # the lantern's glass and its flame, violet and warm
          "crown_light": ("a86bff", 2.4, 1.), "small_light": ("ffc56a", 2.2, 1.)}
TOONS = ("breast", "flaps", "cloak", "crown", "lantern", "small")                              # painted like the rest, but each under its own name
def lights(prefix="LK_", names=LIGHTS):
    """toonkit knows one glow; here lit(name) says which one the next glowing parts get."""
    for n in names:
        m = tk._m["glow"] if n == "echo" else bpy.data.materials.new(prefix + n)
        m.diffuse_color = (*lin(LIGHTS[n][0]), 1)
        tk._m["glow_" + n] = m
def lit(name):
    tk._m["glow"] = tk._m["glow_" + name]
    return dict(mat="glow", tone=(1, 1), jitter=0, edge=0)
def own(objects, name, prefix="LK_"):
    """Gives the painted ones among these parts a material of their own."""
    m = bpy.data.materials.get(prefix + name) or tk._m["painted"].copy()
    m.name = prefix + name
    for o in objects:
        if o.data.materials[0] is tk._m["painted"]:
            o.data.materials[0] = m
def darker_below(objects, low=.30, high=.95, least=.46):
    """The hall's floor is pale: from the knees down he is dark, so that he stands out on it."""
    for o in objects:
        if o.data.materials[0].name.split(".")[0] in {tk._m["glow_" + n].name for n in LIGHTS if "glow_" + n in tk._m}:
            continue
        shade = o.data.color_attributes["Shade"].data
        for l in o.data.loops:
            k = lerp(least, 1, clamp((o.data.vertices[l.vertex_index].co.z - low) / (high - low)))
            c = shade[l.index].color
            shade[l.index].color = (c[0] * k, c[1] * k, c[2] * k, 1)

_seen = {}
def tally(what):
    """Prints what a section cost in triangles."""
    now = {k: sum(len(p.vertices) - 2 for o in v for p in o.data.polygons) for k, v in {"LK_Body": BODY, **PARTS}.items()}
    print("COST", what, {k: n - _seen.get(k, 0) for k, n in now.items() if n != _seen.get(k, 0)})
    _seen.update(now)

PARTS = {}
def part(name):
    return PARTS.setdefault(name, [])

# ---- shapes ------------------------------------------------------------------------------------------------------------------
def spline(points, n):
    """Catmull-Rom through the points, n steps a piece."""
    p = [V(q) for q in points]
    p = [p[0] * 2 - p[1]] + p + [p[-1] * 2 - p[-2]]
    out = []
    for i in range(1, len(p) - 2):
        for k in range(n):
            t = k / n
            a, b, c, d = p[i - 1:i + 3]
            out.append((b * 2 + (c - a) * t + (a * 2 - b * 5 + c * 4 - d) * t * t + (b * 3 - a - c * 3 + d) * t ** 3) * .5)
    return out + [p[-2]]

def lock(points, wide, thick, tint, weight, out=None, n=3, taper=.75, root=.55, five=False, **kw):
    """One lock of hair along a line: a lens in section, a little ridge outside, pointed at the end. out(p): away from the head."""
    line = spline(points, n)
    section = ((-1, -.1), (-.38, .8), (.30, .9), (1, -.1), (0, -.5)) if five else ((-1, -.1), (-.42, .72), (.12, 1.), (.55, .62), (1, -.1), (0, -.55))
    m, loops = len(line) - 1, []
    for i, p in enumerate(line):
        t = i / m
        d = (line[min(i + 1, m)] - line[max(i - 1, 0)]).normalized()
        o = V(out(p)) if out else Z
        o = (o - d * o.dot(d)).normalized()
        s = d.cross(o)
        k = (root + (1 - root) * min(1, t * 3.2)) * (1 if t < taper else max(.02, (1 - t) / (1 - taper)) ** .75)
        loops.append([p + s * wide * .5 * k * x + o * thick * k ** .7 * y for x, y in section])
    return rings(loops, tint, weight, **{"bevel": 0, "tone": (.80, 1.08), "jitter": .015, **kw})

def strip(line, wide, normal, tint, weight, **kw):
    """A flat line of paint on a surface: line of (point, normal), wide per point."""
    bm = bmesh.new()
    rows = []
    for i, (p, o) in enumerate(line):
        d = (line[min(i + 1, len(line) - 1)][0] - line[max(i - 1, 0)][0]).normalized()
        s = d.cross(o).normalized()
        w = wide[i] if isinstance(wide, (list, tuple)) else wide
        rows.append([bm.verts.new(p + s * w * .5), bm.verts.new(p - s * w * .5)])
    for a, b in zip(rows, rows[1:]):
        f = bm.faces.new((a[0], a[1], b[1], b[0]))
        f.normal_update()
        if f.normal.dot(line[0][1]) < 0:
            f.normal_flip()
    return commit(bm, tint, weight, **{"bevel": 0, "tone": (1, 1), "jitter": 0, "edge": 0, "keep": True, **kw})

def fan(rim, middle, normal, tint, weight, **kw):
    """A flat shape of paint from its rim round a middle point."""
    bm = bmesh.new()
    c, v = bm.verts.new(middle), [bm.verts.new(p) for p in rim]
    for i in range(len(v)):
        f = bm.faces.new((c, v[i], v[(i + 1) % len(v)]))
        f.normal_update()
        if f.normal.dot(V(normal)) < 0:
            f.normal_flip()
    return commit(bm, tint, weight, **{"bevel": 0, "tone": (1, 1), "jitter": 0, "edge": 0, "keep": True, **kw})

# ---- a smooth head: a few soft shapes melted together, then a net of points laid over them -----------------------------------------
def melt(a, b, k):
    h = max(k - abs(a - b), 0.) / k
    return min(a, b) - h * h * k * .25
def egg(p, c, r):
    q = V(((p.x - c[0]) / r[0], (p.y - c[1]) / r[1], (p.z - c[2]) / r[2]))
    g = V((q.x / r[0], q.y / r[1], q.z / r[2])).length
    return q.length * (q.length - 1) / g if g > 1e-6 else -min(r)
def pill(p, a, b, ra, rb):
    a, b = V(a), V(b)
    d = b - a
    t = max(0., min(1., (p - a).dot(d) / d.length_squared))
    return (p - a - d * t).length - (ra + (rb - ra) * t)
def trace(field, start_, way, far):
    """From outside inward to the first touch."""
    r, way = 0., V(way).normalized()
    for _ in range(60):
        g = field(V(start_) + way * r)
        r += g * .85
        if g < 1e-5 or r > far:
            break
    return V(start_) + way * r

# ---- things that hang -------------------------------------------------------------------------------------------------------------
class Hang:
    """A chain of points that hangs from a moving anchor: weight, air, a will to keep its own shape, and a body to stay out of."""
    def __init__(self, bones, stiff=.12, air=.10, heavy=1., keep=None):
        self.bones, self.stiff, self.air, self.heavy, self.keep = bones, stiff, air, heavy, keep
        self.p = self.q = None
        self.longer = {}                                                      # joint -> how much further than at rest it may hang from the one before

    def points(self):
        return [HEAD[b] for b in self.bones] + [TAIL[self.bones[-1]]]

    def step(self, frame, wind, dt=1 / 30, sub=4):
        """frame: the matrix its anchor follows. Returns the bones' matrices."""
        rest = self.points()
        want = [frame @ r for r in rest]
        if self.p is None:
            self.p, self.q = [w.copy() for w in want], [w.copy() for w in want]
        from_, h = self.p[0].copy(), dt / sub
        for s in range(sub):
            self.p[0] = from_.lerp(want[0], (s + 1) / sub)
            for i in range(1, len(rest)):
                v = (self.p[i] - self.q[i]) * (1 - self.air / sub * 2)
                pull = V((0, 0, -9.8 * self.heavy)) + V(wind)
                self.q[i] = self.p[i].copy()
                self.p[i] = self.p[i] + v + pull * h * h
                # Its own shape: where the anchor would carry it if it were stiff.
                up = self.p[i - 1] + (want[i] - want[i - 1])
                self.p[i] = self.p[i].lerp(up, self.stiff / sub)
            for _ in range(3):
                for i in range(1, len(rest)):
                    if self.keep:
                        self.p[i] = self.keep(self.p[i], i)
                    d = self.p[i] - self.p[i - 1]
                    self.p[i] = self.p[i - 1] + d.normalized() * ((rest[i] - rest[i - 1]).length + self.longer.get(i, 0.))
        return self.matrices(frame)

    def matrices(self, frame):
        rest, out, turn_ = self.points(), {}, frame.to_3x3()
        for i, b in enumerate(self.bones):
            a, c = rest[i], rest[i + 1]
            was, now = turn_ @ (c - a), self.p[i + 1] - self.p[i]
            turn_ = was.rotation_difference(now).to_matrix() @ turn_
            out[b] = move(self.p[i]) @ turn_.to_4x4() @ move(-a)
        return out

# ---- one rig, many meshes ----------------------------------------------------------------------------------------------------------------
def finish_parts(root, name, rig, parts, shadow=.6, actions=None):
    """Joins each part to a mesh of its own on the rig and writes <name>.fbx, _Animations.fbx, .materials.json and .blend."""
    made = {}
    for key, objects in parts.items():
        o = made[key] = joined(objects, key)
        loose = [v.index for v in o.data.vertices if abs(sum(g.weight for g in v.groups) - 1) > .02 or len(v.groups) > 4]
        if loose:
            bpy.ops.object.select_all(action="DESELECT")
            o.select_set(True)
            bpy.context.view_layer.objects.active = o
            bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=4)
            bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)
        o.parent = rig
        o.modifiers.new("Armature", "ARMATURE").object = rig
    if rig.animation_data:
        rig.animation_data.action = None
    rest(rig)

    def export(path, objects, bake):
        bpy.ops.object.select_all(action="DESELECT")
        for o in objects:
            o.select_set(True)
        bpy.context.view_layer.objects.active = rig
        bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True, object_types={"ARMATURE", "MESH"}, apply_scale_options="FBX_SCALE_ALL",
                                 add_leaf_bones=False, bake_anim=bake, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
                                 bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0., mesh_smooth_type="FACE", colors_type="LINEAR",
                                 use_armature_deform_only=False, primary_bone_axis="Y", secondary_bone_axis="X")
    export(root / f"{name}.fbx", [rig] + list(made.values()), False)
    if actions:
        export(root / f"{name}_Animations.fbx", [rig], True)
    used = [m.name for o in made.values() for m in o.data.materials]
    book = {n: dict(kind="toon", color="#ffffff", shade=True, shadow=shadow) for n in dict.fromkeys(used)}
    for n, (colour, strength, alpha) in LIGHTS.items():
        if "glow_" + n in tk._m and tk._m["glow_" + n].name in used:
            book[tk._m["glow_" + n].name] = dict(kind="glow", color="#" + colour, strength=strength, alpha=alpha)
    (root / f"{name}.materials.json").write_text(json.dumps(book, indent=2) + "\n", encoding="utf-8")
    count = {k: sum(len(p.vertices) - 2 for p in o.data.polygons) for k, o in made.items()}
    print("MODEL", name, "tris", sum(count.values()), count, "bones", len(rig.data.bones))
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(root / f"{name}.blend"), compress=True)
    return made

class Look(Preview):
    """toonkit's preview with all three lights, parts to show or hide, and the game's own camera."""
    def __init__(self, rig, made, size=(900, 1000), line=.0045):
        tk._m["glow"] = tk._m["glow_echo"]
        tk.PREVIEW = Path(PREVIEW)
        super().__init__(rig, tuple(made.values()), size, line)
        self.made = made
        for o in made.values():
            o.modifiers["Ink"].material_offset = 30                       # past the last one, however many a part has
            # The painted ones look alike; for the picture they are one.
            for k, m in enumerate(o.data.materials):
                if m.name != "Ink" and m not in [tk._m[g] for g in tk._m if g.startswith("glow_")]:
                    o.data.materials[k] = tk._m["painted"]
        for n, (colour, _, alpha) in LIGHTS.items():
            if "glow_" + n not in tk._m:
                continue
            m = tk._m["glow_" + n]
            m.use_nodes = True
            nt = m.node_tree
            nt.nodes.clear()
            end, glow = nt.nodes.new("ShaderNodeOutputMaterial"), nt.nodes.new("ShaderNodeEmission")
            glow.inputs[0].default_value = (*(lin(colour) * 1.15), 1)
            if alpha < 1:
                clear, mix_ = nt.nodes.new("ShaderNodeBsdfTransparent"), nt.nodes.new("ShaderNodeMixShader")
                mix_.inputs[0].default_value = alpha
                nt.links.new(clear.outputs[0], mix_.inputs[1])
                nt.links.new(glow.outputs[0], mix_.inputs[2])
                nt.links.new(mix_.outputs[0], end.inputs[0])
                m.surface_render_method = "BLENDED"
            else:
                nt.links.new(glow.outputs[0], end.inputs[0])

    def show(self, *names):
        for k, o in self.made.items():
            o.hide_render = k not in names

    def size(self, w, h):
        bpy.context.scene.render.resolution_x, bpy.context.scene.render.resolution_y = w, h

    def game(self, name, yaw=0., at=(0, 0, 1.), fov=40., back=18., up=11., down=29.):
        """As the game sees it: back and up from him, looking down, for one who stands turned by yaw to the camera."""
        a = radians(yaw)
        side = V((sin(a), cos(a), 0))
        self.cam.data.type = "PERSP"
        self.cam.data.sensor_fit, self.cam.data.angle = "VERTICAL", radians(fov)
        self.cam.location = V(at) * 0 + side * back + V((at[0], at[1], up))
        d = (-side * cos(radians(down)) - V((0, 0, sin(radians(down)))))
        self.cam.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
        s = V((sin(a + .7), cos(a + .7), .9)).normalized()
        self.sun.rotation_euler = (-s).to_track_quat("-Z", "Y").to_euler()
        bpy.context.scene.render.filepath = str(PREVIEW / f"{name}.png")
        bpy.ops.render.render(write_still=True)
        self.cam.data.type = "ORTHO"
