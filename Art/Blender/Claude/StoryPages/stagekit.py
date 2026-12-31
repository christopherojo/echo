"""
The story pages' stage, for use inside Blender: opens a land of the game, puts the game's own figures into it in any pose of their own
clips, lights them and takes the picture with what the ink needs. Every page is made with this, so everybody looks the same everywhere.

Axes are Blender's: x, y on the ground, z up; figures look along +y. `game(x, z, high)` turns the game's own places into them.
"""
import sys
import tempfile
from math import cos, pi, radians, sin
from pathlib import Path

import bpy
import numpy as np
import OpenImageIO as oiio
from mathutils import Matrix, Vector as V

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE), str(HERE.parent)]
CLAUDE = HERE.parent
F = np.float32
TEMP = Path(tempfile.gettempdir()) / "echo-comics"
DRAFT = "draft" in sys.argv


def lin(c):
    c = [int(c[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4 for v in c)


def game(x, z, high=0.):
    return V((-x, -z, high))


# ---- paint --------------------------------------------------------------------------------------------------------------
class Look:
    """How the light falls on figures: the shadow's tint, where light begins, a rim of light along the edge."""
    shade, begin, soft, rim, edge, gain = "6a5a90", .16, .05, "ffffff", .0, 1.


def look(**how):
    return type("Look", (Look,), how)


def _node(nt, kind, **values):
    n = nt.nodes.new("ShaderNode" + kind)
    for k, v in values.items():
        setattr(n, k, v)
    return n


def _colour(nt, flat):
    if flat is None:
        n = _node(nt, "VertexColor")
        n.layer_name = "Shade"
        return n.outputs[0]
    n = _node(nt, "RGB")
    n.outputs[0].default_value = (*flat, 1)
    return n.outputs[0]


def _aov(nt, colour):
    n = nt.nodes.new("ShaderNodeOutputAOV")
    n.aov_name = "paint"
    nt.links.new(colour, n.inputs[0])


def _mix(nt, a, b, k, blend="MIX"):
    n = _node(nt, "Mix", data_type="RGBA", blend_type=blend)
    for v, i in ((k, 0), (a, 6), (b, 7)):
        if isinstance(v, (int, float)):
            n.inputs[i].default_value = v if i == 0 else (v, v, v, 1)
        elif isinstance(v, tuple):
            n.inputs[i].default_value = (*v, 1)
        else:
            nt.links.new(v, n.inputs[i])
    return n.outputs[2]


def _math(nt, op, *values):
    n = _node(nt, "Math", operation=op)
    for i, v in enumerate(values):
        if isinstance(v, (int, float)):
            n.inputs[i].default_value = v
        else:
            nt.links.new(v, n.inputs[i])
    return n.outputs[0]


def _step(nt, value, a, b, c=0., d=1.):
    n = _node(nt, "MapRange", interpolation_type="SMOOTHSTEP")
    nt.links.new(value, n.inputs[0])
    for i, v in ((1, a), (2, b), (3, c), (4, d)):
        n.inputs[i].default_value = v
    return n.outputs[0]


def toon(m, how=Look, flat=None, tint=None, glow=0., ghost=None, wash=None):
    """A figure's paint: its own colours in two tones with a rim. ghost: colour, for somebody who is only remembered."""
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    end, out = _node(nt, "OutputMaterial"), _node(nt, "Emission")
    nt.links.new(out.outputs[0], end.inputs[0])
    colour = _colour(nt, flat)
    if wash:
        colour = _mix(nt, colour, wash, 1., "MULTIPLY")
    if tint:
        colour = _mix(nt, colour, lin(tint[0]), tint[1], tint[2] if len(tint) > 2 else "MIX")
    _aov(nt, colour)
    if glow:
        nt.links.new(colour, out.inputs[0])
        out.inputs[1].default_value = glow
        return m
    diffuse, seen = _node(nt, "BsdfDiffuse"), _node(nt, "ShaderToRGB")
    diffuse.inputs[0].default_value = (1, 1, 1, 1)
    nt.links.new(diffuse.outputs[0], seen.inputs[0])
    split, hue = _node(nt, "SeparateColor", mode="HSV"), _node(nt, "CombineColor", mode="HSV")
    nt.links.new(seen.outputs[0], split.inputs[0])
    t = _step(nt, split.outputs[2], how.begin - how.soft, how.begin + how.soft)
    nt.links.new(split.outputs[0], hue.inputs[0])
    nt.links.new(split.outputs[1], hue.inputs[1])
    # A second, softer step inside the light keeps large forms round.
    nt.links.new(_step(nt, split.outputs[2], .25, .95, .84 * how.gain, 1.08 * how.gain), hue.inputs[2])
    colour = _mix(nt, colour, _mix(nt, lin(how.shade), hue.outputs[0], t), 1., "MULTIPLY")
    if how.edge or ghost:
        face = _node(nt, "LayerWeight")
        face.inputs[0].default_value = .5
        if ghost:
            r = _step(nt, face.outputs[1], .25, .95)
            colour = _mix(nt, colour, lin(ghost), .55)
            colour = _mix(nt, colour, tuple(1.5 * v for v in lin(ghost)), r)
        else:
            r = _step(nt, face.outputs[1], .62, .74)
            k = _math(nt, "MULTIPLY", r, _math(nt, "MULTIPLY", how.edge, _math(nt, "ADD", .25, t)))
            colour = _mix(nt, colour, lin(how.rim), k, "ADD")
    nt.links.new(colour, out.inputs[0])
    return m


def kind_of(m):
    return m.name.split(".")[0].split("_")[-1].rstrip("0123456789")


def land_paint(m, water="6f9fc8", mirror=.4, glow=1.6, dim=None):
    """The game's own vertex colours; what shines or is sky keeps its light. As in the pictures between the stages."""
    kind = kind_of(m)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    end = _node(nt, "OutputMaterial")
    if kind in ("water", "sea"):
        s = _node(nt, "BsdfPrincipled")
        s.inputs["Base Color"].default_value = (*lin(water), 1)
        s.inputs["Roughness"].default_value = .1
        s.inputs["Metallic"].default_value = mirror
        _aov(nt, _colour(nt, lin(water)))
        nt.links.new(s.outputs[0], end.inputs[0])
        return
    if kind in ("flame", "skylight"):
        s = _node(nt, "Emission")
        s.inputs[1].default_value = 2.2 if kind == "flame" else 1.
        nt.links.new(_colour(nt, m.diffuse_color[:3] if kind == "flame" else None), s.inputs[0])
        nt.links.new(s.outputs[0], end.inputs[0])
        return
    if kind == "molten":                                    # its colours are orders to the game's shader, not paint
        s, noise, ramp = _node(nt, "Emission"), _node(nt, "TexNoise"), _node(nt, "ValToRGB")
        noise.inputs["Scale"].default_value = 9
        ramp.color_ramp.elements[0].color, ramp.color_ramp.elements[1].color = (*lin("d8552a"), 1), (*lin("ffc268"), 1)
        ramp.color_ramp.elements[0].position, ramp.color_ramp.elements[1].position = .38, .68
        nt.links.new(noise.outputs[0], ramp.inputs[0])
        nt.links.new(ramp.outputs[0], s.inputs[0])
        nt.links.new(s.outputs[0], end.inputs[0])
        return
    colour = _colour(nt, None)
    if dim:
        colour = _mix(nt, colour, lin(dim[0]), dim[1], dim[2] if len(dim) > 2 else "MIX")
    if kind in ("sky", "cloud", "glow", "light", "fire", "shaft", "dapple", "mist", "ring", "gold"):
        s = _node(nt, "Emission")
        s.inputs[1].default_value = dict(sky=1., cloud=.95).get(kind, glow)
    else:
        s = _node(nt, "BsdfDiffuse")
        _aov(nt, colour)
    nt.links.new(colour, s.inputs[0])
    nt.links.new(s.outputs[0], end.inputs[0])


# ---- figures ------------------------------------------------------------------------------------------------------------
class Figure:
    """One of the game's figures, posed. Bones are turned about axes of the whole figure: x to its right, y ahead, z up."""

    def __init__(self, stage, objects, name):
        self.stage, self.objects, self.name = stage, objects, name
        self.rig = next((o for o in objects if o.type == "ARMATURE"), None)
        self.meshes = [o for o in objects if o.type == "MESH"]
        self.root = stage.link(bpy.data.objects.new(name + " root", None))
        for o in objects:
            if o.parent not in objects:
                if name in TURNED:
                    o.matrix_world = Matrix.Rotation(pi, 4, "Z") @ o.matrix_world
                o.parent = self.root

    # -- where
    def at(self, *p, yaw=0., size=1., lean=0., tip=0.):
        """yaw: to the left about its feet. tip: backwards (90 lies on its back). lean: to its right."""
        turn = Matrix.Rotation(radians(yaw), 4, "Z") @ Matrix.Rotation(radians(tip), 4, "X") @ Matrix.Rotation(radians(lean), 4, "Y")
        self.root.matrix_world = Matrix.Translation(V(p)) @ turn @ Matrix.Scale(size, 4)
        bpy.context.view_layer.update()
        return self

    def look(self, target, more=0.):
        """Turns the whole figure towards a point on the ground."""
        here = self.root.matrix_world.translation.copy()
        d = V(target) - here
        return self.at(*here, yaw=np.degrees(np.arctan2(-d.x, d.y)) + more, size=self.root.matrix_world.to_scale().x)

    # -- pose
    def clip(self, name, frame=None, share=None):
        a = next(a for a in bpy.data.actions if a.name.split("|")[-1].split(".")[0] == name and a.get("of") == CLIPS.get(self.name, self.name))
        rig = self.rig
        rig.animation_data_create()
        rig.animation_data.action = a
        f0, f1 = a.frame_range
        f = f0 + (f1 - f0) * share if share is not None else frame if frame is not None else f0
        bpy.context.scene.frame_set(int(f), subframe=f - int(f))
        keep = [(b, b.matrix_basis.copy()) for b in rig.pose.bones]
        rig.animation_data.action = None
        for b, m in keep:
            b.matrix_basis = m
        bpy.context.view_layer.update()
        return self

    def bone(self, name):
        """The guards' name for a bone, in the words of the Keeper's skeleton if this figure has that one."""
        if name in self.rig.pose.bones or "fore_r" not in self.rig.pose.bones:
            return name
        for a, b in KEEPER_BONES:
            if name.startswith(a):
                return name.replace(a, b)
        return name

    def has(self, bone):
        return self.bone(bone) in self.rig.pose.bones

    def matrix(self, bone):
        return self.rig.matrix_world @ self.rig.pose.bones[self.bone(bone)].matrix

    def spot(self, bone):
        return self.matrix(bone).translation.copy()

    def _axes(self):
        return self.root.matrix_world.to_3x3().normalized()

    def _spin(self, bone, r):
        m = self.matrix(bone)
        at = m.translation.copy()
        self.rig.pose.bones[self.bone(bone)].matrix = self.rig.matrix_world.inverted() @ Matrix.Translation(at) @ r.to_4x4() @ Matrix.Translation(-at) @ m
        bpy.context.view_layer.update()

    def turn(self, bone, axis, degrees):
        self._spin(bone, Matrix.Rotation(radians(degrees), 3, self._axes() @ V(axis)))
        return self

    def nod(self, down=0., side=0., tilt=0.):
        """The head: down, to the left, onto the shoulder; the neck takes a third of it."""
        neck, head = ("neck_01", "Head") if self.has("neck_01") else ("neck", "head")
        for bone, k in ((neck, .35), (head, .65)):
            if self.has(bone):
                self.turn(bone, (0, 0, 1), side * k).turn(bone, (1, 0, 0), -down * k).turn(bone, (0, 1, 0), tilt * k)
        return self

    def bow(self, down=0., side=0., twist=0.):
        spine = [b for b in ("spine_01", "spine_02", "spine_03") if b in self.rig.pose.bones] or ["spine", "chest"]
        for bone in spine:
            k = 1 / len(spine)
            self.turn(bone, (1, 0, 0), -down * k).turn(bone, (0, 0, 1), twist * k).turn(bone, (0, 1, 0), side * k)
        return self

    def aim(self, bone, child, way, own=True):
        """The bone points at `child` along `way` (in the figure's own axes)."""
        way = self._axes() @ V(way) if own else V(way)
        self._spin(bone, (self.spot(child) - self.spot(bone)).rotation_difference(way).to_matrix())
        return self

    def reach(self, side, goal, pole=(0, -.4, -1), own=False):
        """The hand (its wrist) goes to a point of the world; the elbow leans towards `pole` (own axes)."""
        goal = self.root.matrix_world @ V(goal) if own else V(goal)
        a, b, c = (self.spot(n + side) for n in ("upperarm", "lowerarm", "hand"))
        l1, l2 = (b - a).length, (c - b).length
        d = goal - a
        far = max(abs(l1 - l2) * 1.01, min(d.length, (l1 + l2) * .999))
        d.normalize()
        p = self._axes() @ V(pole)
        p = (p - d * p.dot(d)).normalized()
        k = (l1 * l1 + far * far - l2 * l2) / (2 * far)
        elbow = a + d * k + p * max(0., l1 * l1 - k * k) ** .5
        self.aim("upperarm" + side, "lowerarm" + side, elbow - a, own=False)
        self.aim("lowerarm" + side, "hand" + side, a + d * far - self.spot("lowerarm" + side), own=False)
        return self

    def palm(self, side, fingers, palm, own=True):
        """The hand points along `fingers` and its inner side faces `palm`."""
        axes = self._axes() if own else Matrix.Identity(3)
        f, p = (axes @ V(fingers)).normalized(), axes @ V(palm)
        p = (p - f * p.dot(f)).normalized()
        # The hand's own frame, from its bones: along the middle finger; the palm looks down in the rest pose.
        rest = self.rig.data.bones[self.bone("hand" + side)].matrix_local.to_3x3()
        s = 1 if side == "_r" else -1
        f0, p0 = rest.inverted() @ V((s, 0, 0)), rest.inverted() @ V((0, 0, -1))
        have = Matrix((f0, p0, f0.cross(p0))).transposed()
        want = Matrix((f, p, f.cross(p))).transposed()
        m = self.matrix("hand" + side)
        turn = want @ have.inverted()
        self.rig.pose.bones[self.bone("hand" + side)].matrix = self.rig.matrix_world.inverted() @ (Matrix.Translation(m.translation) @ turn.to_4x4() @ Matrix.Scale(m.to_scale().x, 4))
        bpy.context.view_layer.update()
        return self

    def fingers(self, side, curl):
        """0 a flat hand, 1 a fist."""
        s = 1 if side == "_r" else -1
        if "fing" + side in self.rig.pose.bones:
            self._curl("fing" + side, s, 70 * curl)._curl("tip" + side, s, 80 * curl)._curl("thumb" + side, s, 25 * curl)
        for finger in ("index", "middle", "ring", "pinky"):
            for k in (1, 2, 3):
                n = f"{finger}_0{k}{side}"
                if self.has(n):
                    b = self.rig.pose.bones[n]
                    r = b.bone.matrix_local.to_3x3()
                    bend = (0, 75, 60)[k - 1] * curl
                    b.matrix_basis = (r.inverted() @ Matrix.Rotation(s * radians(bend), 3, "Y") @ r).to_4x4()
        bpy.context.view_layer.update()
        return self

    def _curl(self, name, s, bend):
        b = self.rig.pose.bones[name]
        r = b.bone.matrix_local.to_3x3()
        b.matrix_basis = (r.inverted() @ Matrix.Rotation(s * radians(bend), 3, "Y") @ r).to_4x4()
        bpy.context.view_layer.update()
        return self

    def carry(self, thing, bone, at, turn=(0, 0, 0), size=1.):
        """Something that goes with a bone; `at` and `turn` are in the figure's own axes as it stands at rest, arms out."""
        rest = self.rig.data.bones[self.bone(bone)].matrix_local
        r = Matrix.Rotation(radians(turn[2]), 4, "Z") @ Matrix.Rotation(radians(turn[1]), 4, "Y") @ Matrix.Rotation(radians(turn[0]), 4, "X")
        root = thing.root if isinstance(thing, Figure) else thing
        root.matrix_world = self.matrix(bone) @ rest.inverted() @ Matrix.Translation(V(at)) @ r @ Matrix.Scale(size, 4)
        bpy.context.view_layer.update()
        return self

    # -- looks
    def show(self, *names):
        for o in self.meshes:
            o.hide_render = not any(o.name.startswith(n) for n in names)
        return self

    def hide(self, *names):
        for o in self.meshes:
            if any(o.name.startswith(n) for n in names):
                o.hide_render = True
        return self

    def paint(self, how=None, tint=None, ghost=None, only=None, glow=None, flat=None):
        """Its own materials, so that the same figure can look different elsewhere in the picture."""
        done, self.how = {}, how or self.stage.look
        if ghost:
            self.dye = 0                                    # who is only remembered wears no colour
        for o in self.meshes:
            for i, m in enumerate(o.data.materials):
                if m is None or (only and not any(k in m.name for k in only)):
                    continue
                if m.name not in done:
                    done[m.name] = n = m.copy()
                    lit, colour, wash = m.get("lit", 0.), m.get("flat"), m.get("wash")
                    c = tuple(flat) if flat else tuple(colour) if colour is not None else None
                    toon(n, how or self.stage.look, c, None if lit else tint, (glow if glow is not None else 1.6) if lit else 0., None if lit else ghost, tuple(wash) if wash is not None else None)
                o.data.materials[i] = done[m.name]
        return self

    def hold(self, thing, bone="hand_r", shift=(0, 0, 0), turn=(0, 0, 0), size=1.):
        """Something in the hand: shift and turn in the hand's own axes."""
        m = self.matrix(bone)
        r = Matrix.Rotation(radians(turn[2]), 4, "Z") @ Matrix.Rotation(radians(turn[1]), 4, "Y") @ Matrix.Rotation(radians(turn[0]), 4, "X")
        root = thing.root if isinstance(thing, Figure) else thing
        root.matrix_world = Matrix.Translation(m.translation) @ m.to_3x3().normalized().to_4x4() @ Matrix.Translation(V(shift)) @ r @ Matrix.Scale(size, 4)
        bpy.context.view_layer.update()
        return self


CAST = {
    "Guard": "EchoGuard/EchoGuard.blend", "Keeper": "LanternKeeper/LanternKeeper.blend", "Lady": "GuardLord/GuardLord.blend",
    "Hare": "MillHare/MillHare.blend", "Ray": "MirrorRay/MirrorRay.blend", "Stag": "BelfryStag/BelfryStag.blend",
    "Ram": "ClockhornRam/ClockhornRam.blend", "Pangolin": "KilnPangolin/KilnPangolin.blend", "Heron": "LanternHeron/LanternHeron.blend",
    "Dawn": "ValleyHounds/HoundDawn.blend", "Dusk": "ValleyHounds/HoundDusk.blend", "Kite": "ValleyPeople/KiteMaker.blend",
    "Baker": "ValleyPeople/Baker.blend", "Miller": "ValleyPeople/Miller.blend", "Washer": "ValleyPeople/Washer.blend",
    "Porter": "Residents/Porter.blend", "Customer": "Residents/Customer.blend", "Fishmonger": "Residents/Fishmonger.blend", "Salter": "Residents/Salter.blend",
    "Gold": "Soldiers/FrontGold.blend", "Tide": "Soldiers/FrontTide.blend", "Sentry": "Soldiers/Sentry.blend",
    "Wayguard": "HighmarchFoes/Wayguard/Wayguard.blend",
    "King": "StoryPages/Figures/King.blend", "Crown": "StoryPages/Figures/Crown.blend", "Clasps": "StoryPages/Figures/Clasps.blend", "Hood": "StoryPages/Figures/Hood.blend", "Map": "StoryPages/Figures/Map.blend",
    "Sword": "StoryPages/Figures/Sword.blend",
    **{f"King{i}": f"StoryPages/Figures/King{i}.blend" for i in (1, 2, 3, 4)},     # the king in the years before he is old
    "Stops": "StoryPages/Figures/Stops.blend",
    "Drummer": "DrumCaptain/DrumCaptain.blend", "Ferrywoman": "FerryWarden/FerryWarden.blend",
    "Wright": "StoryPages/Figures/Cablewright.blend",      # the guard of the bridges; the model comes from the branch claude/new-guard-boss-0f32ed
}
KEEPER_BONES = (("upperarm", "arm"), ("lowerarm", "fore"), ("clavicle", "shoulder"), ("Head", "head"), ("neck_01", "neck"), ("pelvis", "hips"), ("thigh", "leg"), ("calf", "shin"), ("ball", "toe"), ("spine_03", "chest"), ("spine_02", "chest"), ("spine_01", "spine"))
CLIPS = {k: "Keeper" for k in ("King", "King1", "King2", "King3", "King4", "Hood")}     # they have the Keeper's bones
TURNED = ("Lady", "Hare")                                   # their files look the other way
SHINES = ("echo", "glow", "light", "lamp", "warm", "flame", "ghost", "spark", "heart", "shred")


# ---- the stage ----------------------------------------------------------------------------------------------------------
class Stage:
    def __init__(self, land=None, hide=(), **how):
        if land:
            bpy.ops.wm.open_mainfile(filepath=str(CLAUDE / land))
        else:
            bpy.ops.wm.read_factory_settings(use_empty=True)
        self.scene = s = bpy.context.scene
        self.look = Look
        for o in list(s.objects):
            if o.type in ("LIGHT", "CAMERA"):
                bpy.data.objects.remove(o)
        self.land = list(s.objects)
        for m in bpy.data.materials:
            land_paint(m, **how)
        for o in self.land:
            if o.type != "MESH":
                continue
            names = [m.name.split(".")[0] for m in o.data.materials if m]
            if any(n.endswith("unseen") for n in names) or any(o.name.startswith(h) for h in hide):
                o.hide_render = True
            if any(n.endswith(("_sky", "_cloud", "_far", "_glow", "_light", "_shaft", "_dapple", "_mist")) for n in names):
                o.visible_shadow = False
        self.cam = bpy.data.objects.new("Eye", bpy.data.cameras.new("Eye"))
        self.cam.data.sensor_fit, self.cam.data.clip_end, self.cam.data.clip_start = "HORIZONTAL", 3000, .02
        s.collection.objects.link(self.cam)
        s.camera = self.cam
        s.world = bpy.data.worlds.new("World")
        s.world.use_nodes = True
        s.render.engine = "BLENDER_EEVEE_NEXT"
        s.eevee.use_raytracing = land is not None
        s.eevee.use_shadows = True
        s.eevee.taa_render_samples = 12 if DRAFT else 32
        s.view_settings.view_transform = "Standard"
        s.render.film_transparent = True
        s.render.image_settings.file_format = "OPEN_EXR_MULTILAYER"
        s.render.image_settings.color_depth = "32"
        view = s.view_layers[0]
        view.use_pass_z = view.use_pass_normal = True
        aov = view.aovs.add()
        aov.name, aov.type = "paint", "COLOR"
        self.mine = []
        self.air("b9b4e6", .8)

    # -- things
    def link(self, o):
        self.scene.collection.objects.link(o)
        self.mine.append(o)
        return o

    def clear(self):
        """Everything that was put into the land goes; the land stays."""
        for o in self.mine:
            bpy.data.objects.remove(o)
        self.mine = []
        self.look = Look
        for o in self.land:
            if o.get("was") is not None:
                o.hide_render = bool(o["was"])
        return self

    def _hide(self, names, hidden):
        for o in self.land:
            if any(o.name.startswith(n) for n in names):
                if o.get("was") is None:
                    o["was"] = o.hide_render
                o.hide_render = hidden
        return self

    def without(self, *names):
        """Hides parts of the land for this picture."""
        return self._hide(names, True)

    def also(self, *names):
        return self._hide(names, False)

    def cast(self, name, **paint):
        """name: one of CAST. paint: see Figure.paint."""
        source = CLIPS.get(name, name)
        known = any(a.get("of") == source for a in bpy.data.actions)
        if source != name and not known:
            with bpy.data.libraries.load(str(CLAUDE / CAST[source])) as (there, here):
                here.actions = list(there.actions)
            for a in here.actions:
                a["of"], a.use_fake_user, known = source, True, True
        with bpy.data.libraries.load(str(CLAUDE / CAST[name])) as (there, here):
            here.objects = list(there.objects)
            here.actions = [] if known else list(there.actions)
        for a in here.actions:
            a["of"] = name
            a.use_fake_user = True
        objects = []
        for o in here.objects:
            if o.type not in ("MESH", "ARMATURE", "EMPTY"):
                bpy.data.objects.remove(o)
                continue
            objects.append(self.link(o))
            o.hide_render = o.hide_viewport = False
            if o.type == "ARMATURE":
                o.animation_data_clear()
            if o.type == "MESH":
                painted = o.data.color_attributes.get("Shade") is not None
                for m in o.data.materials:
                    if m and "lit" not in m:
                        lit = any(m.name.split(".")[0].split("_", 1)[-1].endswith(k) for k in SHINES)
                        m["lit"] = 1. if lit else 0.
                        own = list(m.diffuse_color[:3])
                        if lit or not painted:
                            m["flat"] = own
                        elif min(own) < .7:                 # white paint under a colour of its own
                            m["wash"] = own
        f = Figure(self, objects, name)
        f.paint(**paint)
        return f

    # -- light
    def air(self, colour, strength):
        b = self.scene.world.node_tree.nodes["Background"]
        b.inputs[0].default_value, b.inputs[1].default_value = (*lin(colour), 1), strength
        return self

    def sun(self, strength, colour, side, high, soft=3.):
        """side: where the light comes from, seen by the camera: 0 from behind it, 90 from the right, 180 against it."""
        o = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
        o.data.energy, o.data.color, o.data.angle = strength, lin(colour), radians(soft)
        back = self.cam.matrix_world.to_quaternion() @ V((0, 0, 1))
        a = np.arctan2(back.y, back.x) + radians(side)
        way = V((cos(a) * cos(radians(high)), sin(a) * cos(radians(high)), sin(radians(high))))
        o.rotation_euler = way.to_track_quat("Z", "Y").to_euler()
        return self.link(o)

    def lamp(self, at, colour, power, radius=.12, shadow=True):
        o = bpy.data.objects.new("Lamp", bpy.data.lights.new("Lamp", "POINT"))
        o.data.energy, o.data.color, o.data.shadow_soft_size, o.data.use_shadow = power, lin(colour), radius, shadow
        o.location = at
        return self.link(o)

    # -- camera
    def eye(self, at, to, fov=40., roll=0.):
        """fov across the picture's width."""
        at, to = V(at), V(to)
        self.cam.data.angle = radians(fov)
        self.cam.matrix_world = Matrix.Translation(at) @ (to - at).to_track_quat("-Z", "Y").to_matrix().to_4x4() @ Matrix.Rotation(radians(roll), 4, "Z")
        bpy.context.view_layer.update()
        return self

    def on_screen(self, p):
        """Where a point lies in the picture last taken: shares from the top left, and how far away."""
        from bpy_extras.object_utils import world_to_camera_view
        q = world_to_camera_view(self.scene, self.cam, V(p))
        return q.x, 1 - q.y, q.z

    def ground(self, x, y, top=500.):
        """The land's height under a place; not that of a gap between two paving stones."""
        q = sorted(self._under(x + a, y + b, top) for a, b in ((0, 0), (.09, .02), (-.09, -.02), (-.02, .09), (.02, -.09), (.2, .1), (-.2, -.1)))
        q = [z for z in q if z > q[-1] - 1]
        return q[len(q) // 2]

    def _under(self, x, y, top):
        g = bpy.context.evaluated_depsgraph_get()
        spot = V((x, y, top))
        for _ in range(60):
            hit, p, _, _, o, _ = self.scene.ray_cast(g, spot, V((0, 0, -1)))
            if not hit:
                return 0.
            o = o.original
            if not o.hide_render and o in self.land and not any(m and m.name.split(".")[0].endswith(("_sky", "_cloud", "_leafy", "_mist")) for m in o.data.materials):
                return p.z
            spot = p - V((0, 0, .01))
        return 0.

    # -- the picture
    def shoot(self, w, h, only=None, holdout=None, behind=None, scale=2.):
        """
        Takes the picture w x h, larger by `scale` until the ink is on it.
        only: figures and things to be seen, everything else hidden. holdout: things that only cut holes into it.
        behind: figures that cast their shadow and are not seen themselves.
        """
        k = 1. if DRAFT else scale
        s = self.scene
        s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = round(w * k), round(h * k), 100
        shown = [(o, o.hide_render, o.is_holdout, o.visible_camera) for o in s.objects]
        flat = lambda things: {o for t in (things or ()) for o in (t.objects if isinstance(t, Figure) else [t])}
        keep, hole, ghost = flat(only), flat(holdout), flat(behind)
        for o in s.objects:
            if o.type not in ("MESH", "CURVE"):
                continue
            if only is not None and o not in keep and o not in hole:
                o.hide_render = True
            if o in hole:
                o.is_holdout = True
            if o in ghost:
                o.visible_camera = False
        TEMP.mkdir(exist_ok=True)
        path = TEMP / f"shot_{np.random.randint(1 << 30)}.exr"
        s.render.filepath = str(path)
        bpy.ops.render.render(write_still=True)
        for o, a, b, c in shown:
            o.hide_render, o.is_holdout, o.visible_camera = a, b, c
        return Shot(path, w, h)


class Shot:
    """What the camera saw, with depth, normals and flat colours for the ink."""

    def __init__(self, path, w, h):
        f = oiio.ImageInput.open(str(path))
        names = f.spec().channelnames
        a = f.read_image(oiio.FLOAT).astype(F)
        f.close()
        path.unlink()

        def pick(tag, parts):
            return np.dstack([a[..., next(i for i, n in enumerate(names) if tag in n and n.endswith("." + p))] for p in parts])
        self.rgba = pick("Combined", "RGBA")
        self.z = pick("Depth", "Z")[..., 0]
        self.normal = pick("Normal", "XYZ")
        self.flat = pick("paint", "RGB")
        self.w, self.h, self.k = w, h, a.shape[1] / w
