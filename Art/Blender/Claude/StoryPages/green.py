"""What was under the tangle: the game's own places overgrown, a forest, animals. For the pages of the end."""
import numpy as np

from plants import ball, flowers, tree
from scenes import LANDS, sheet, stick, thorns, V
from stagekit import _mix, _node, _step, bpy, kind_of, land_paint, lin, Matrix, toon

LEAVES = ("4f8f4a", "6fae52", "8cc45c")
SPRING = ("5c9c4c", "8cc45c", "f0a8c4", "a9d46c", "f7c6d8")


def overgrown(s, land, much=.9, stone="d9cfc0", grey=.55, moss=("5f8f42", "93bf58"), leaf=("2f4a2c", "a9d46c")):
    """
    The land's own materials with moss and grass on everything that looks up, and the violet washed out of its stones. Every picture on this
    land has to say what it wants: much None gives it its own paint back. With white moss it has snowed.
    """
    for m in {m for o in s.land if o.type == "MESH" for m in o.data.materials if m}:
        land_paint(m, **LANDS[land].get("paint", {}))
        what, nt = kind_of(m), m.node_tree
        body = next((n for n in nt.nodes if n.type == "BSDF_DIFFUSE"), None)
        if much is None or body is None:
            continue
        colour = body.inputs[0].links[0].from_socket
        bw = _node(nt, "RGBToBW")
        nt.links.new(colour, bw.inputs[0])
        wash = _node(nt, "ValToRGB")
        for e, c, at in zip(wash.color_ramp.elements, (leaf if what == "leafy" else ("4a4038", stone)), (.02, .75)):
            e.color, e.position = (*lin(c), 1), at
        nt.links.new(bw.outputs[0], wash.inputs[0])
        colour = _mix(nt, colour, wash.outputs[0], .8 if what == "leafy" else grey)
        if what != "leafy":
            up, seen = _node(nt, "SeparateXYZ"), _node(nt, "NewGeometry")
            nt.links.new(seen.outputs["Normal"], up.inputs[0])
            rough, place = _node(nt, "TexNoise"), _node(nt, "NewGeometry")
            rough.inputs["Scale"].default_value = .55
            nt.links.new(place.outputs["Position"], rough.inputs["Vector"])
            tone = _node(nt, "TexNoise")
            tone.inputs["Scale"].default_value = .23
            nt.links.new(place.outputs["Position"], tone.inputs["Vector"])
            green = _mix(nt, lin(moss[0]), lin(moss[1]), _step(nt, tone.outputs[0], .35, .65))
            where = _step(nt, up.outputs[2], .25, .55, 0., 1.)
            k = _node(nt, "Math", operation="MULTIPLY")
            nt.links.new(where, k.inputs[0])
            nt.links.new(_step(nt, rough.outputs[0], .62 - .38 * much, .70 - .38 * much, 0., 1.), k.inputs[1])
            colour = _mix(nt, colour, green, k.outputs[0])
        nt.links.new(colour, body.inputs[0])
        for n in nt.nodes:                                  # what the ink takes for paint
            if n.type == "OUTPUT_AOV":
                nt.links.new(colour, n.inputs[0])
    return s


def tangled(s, *names, bark="6b4a36"):
    """The tangle's own roots, when it has done its work: bark and moss."""
    for o in s.land:
        if o.type == "MESH" and o.name.startswith(names):
            for i, m in enumerate(o.data.materials):
                if m:
                    known = bpy.data.materials.get("Bark") or bpy.data.materials.new("Bark")
                    o.data.materials[i] = toon(known, s.look, lin(bark))
    return s


def deer(s, x, y, size=1., turn=0., z=None, antlers=True, fur="b07a4c", down=0., clear=None):
    """A real one. It looks along +x at turn 0; down: how far it has its head in the grass."""
    z = s.ground(x, y) if z is None else z
    before = len(s.mine)
    pale, dark = "ecd9be", "4a3226"
    B = lambda p, r, c, lean=0.: ball(s, p, r, c, lean, detail=3)
    B((0, 0, 1.0), (.46, .19, .21), fur), B((.34, 0, 1.03), (.20, .17, .23), fur, -10), B((-.36, 0, 1.03), (.18, .175, .20), fur), B((-.52, 0, 1.08), (.06, .055, .10), pale, -20), B((0, 0, .90), (.36, .15, .13), pale)
    neck = [V((.44, 0, 1.10)), V((.58 + .10 * down, 0, 1.32 - .62 * down)), V((.66 + .16 * down, 0, 1.56 - 1.05 * down))]
    stick(s, neck, .125, fur, r1=.075)
    h = neck[-1]
    B(h + V((.05, 0, .03)), (.115, .075, .075), fur, 18 + 30 * down), B(h + V((.155, 0, -.015 - .03 * down)), (.075, .045, .042), pale, 22 + 30 * down), B(h + V((.225, 0, -.035 - .05 * down)), .020, dark)
    for q in (-1, 1):
        B(h + V((-.02, .10 * q, .07)), (.035, .085, .040), fur), B(h + V((.085, .064 * q, .045)), .015, dark)
        if antlers:
            a = h + V((.0, .035 * q, .09))
            line = [a, a + V((-.10, .10 * q, .16)), a + V((-.10, .20 * q, .34)), a + V((.02, .24 * q, .50))]
            stick(s, line, .018, "d9c6a2", r1=.007)
            for j, w in ((1, (.12, .02 * q, .12)), (2, (.14, .02 * q, .10))):
                stick(s, [line[j], line[j] + V(w)], .013, "d9c6a2", r1=.005)
        for fx, bend in ((.36, .03), (-.38, -.06)):
            fx += .05 * q
            stick(s, [V((fx, .10 * q, .95)), V((fx + bend, .10 * q, .50)), V((fx, .10 * q, .05))], .050, fur, r1=.024)
            B((fx + .015, .10 * q, .035), (.035, .028, .035), dark)
    made = s.mine[before:]
    m = Matrix.Translation(V((x, y, z))) @ Matrix.Rotation(np.radians(turn), 4, "Z") @ Matrix.Scale(size, 4)
    for o in made:
        o.matrix_world = m @ o.matrix_world
    bpy.context.view_layer.update()
    return made


def bird(s, at, size=.3, turn=0., colour="f7f0e4", flies=True, wing="e2d4c4", up=.5):
    """A small bird; flying, or sitting somewhere."""
    before = len(s.mine)
    ball(s, (0, 0, 0), (.30, .16, .17), colour, -14), ball(s, (.27, 0, .13), .125, colour), ball(s, (.42, 0, .11), (.075, .03, .03), "e8a040", 10)
    for q in (-1, 1):
        ball(s, (.31, .085 * q, .16), .020, "1a1018", detail=1)
        if flies:
            sheet(s, "Wing", wing, [(.14, .10 * q, .05), (.02, .52 * q, .05 + .42 * up), (-.10, 1.0 * q, .02 + .55 * up), (-.20, .55 * q, .02 + .25 * up), (-.20, .12 * q, .02)])
        else:
            ball(s, (-.05, .13 * q, .02), (.24, .045, .10), wing, -10)
    sheet(s, "Tail", wing, [(-.24, .06, .0), (-.58, .11, -.06), (-.60, -.11, -.06), (-.24, -.06, .0)])
    made = s.mine[before:]
    m = Matrix.Translation(V(at)) @ Matrix.Rotation(np.radians(turn), 4, "Z") @ Matrix.Scale(size, 4)
    for o in made:
        o.matrix_world = m @ o.matrix_world
    bpy.context.view_layer.update()
    return made


def grass(s, x, y, wide, deep, count, seed=0, tall=(.10, .26), colours=("5f8f42", "7fb04c", "93bf58"), z=None):
    q, out = np.random.default_rng(seed), []
    for k in range(count):
        a, b, h = x + q.uniform(-wide, wide), y + q.uniform(-deep, deep), q.uniform(*tall)
        g = s.ground(a, b) if z is None else z
        for j in range(4):
            w, lean = q.uniform(-.05, .05), q.uniform(-.10, .10)
            out.append(sheet(s, "Blade", colours[(k + j) % len(colours)], [(a + w - .024, b, g - .03), (a + w + .024, b, g - .03), (a + w + lean * .6 + .017, b, g + h * .6), (a + w + lean, b, g + h), (a + w + lean * .5 - .017, b, g + h * .5)]))
    return out


def great_tree(s, x, y, z, tall, thick, seed=0, leaves=LEAVES, crown=1., low=.52, count=26, blossom=None):
    """The young tree, a hundred years on: a trunk as wide as a house, roots like arms, and a roof of leaves."""
    q = np.random.default_rng(seed)
    bark = "7a5640"
    out = [stick(s, [V((x, y, z - .3)), V((x + .03 * tall, y, z + .22 * tall)), V((x - .02 * tall, y, z + .42 * tall)), V((x + .02 * tall, y, z + .62 * tall))], thick, bark, r1=thick * .55)]
    for k in range(15):                                     # its bark, in long folds
        a = 2 * np.pi * k / 15 + q.uniform(-.1, .1)
        at = lambda h, lean, r: V((x + lean * tall + np.cos(a + .25 * np.sin(h * 5 + k)) * r, y + np.sin(a + .25 * np.sin(h * 5 + k)) * r, z + h * tall))
        out.append(stick(s, [at(-.02, .0, thick * 1.02), at(.10, .012, thick * .95), at(.22, .03, thick * .86), at(.32, .008, thick * .78), at(.42, -.02, thick * .70), at(.54, .01, thick * .60)], thick * q.uniform(.10, .17), ("66463a", "8d6750", "5d4035")[k % 3], r1=thick * .05))
    for k in range(8):
        a = 2 * np.pi * k / 8 + q.uniform(-.2, .2)
        r = thick * q.uniform(2.2, 3.4)
        out.append(stick(s, [V((x, y, z + thick * 1.5)), V((x + np.cos(a) * thick * .9, y + np.sin(a) * thick * .9, z + thick * .55)), V((x + np.cos(a) * r * .7, y + np.sin(a) * r * .7, z + thick * .14)), V((x + np.cos(a) * r, y + np.sin(a) * r, z - thick * .1))], thick * .42, bark, r1=thick * .10))
    for k in range(9):
        a = 2 * np.pi * k / 9 + q.uniform(-.3, .3)
        h, r = q.uniform(.34, .60) * tall, q.uniform(.22, .42) * tall * crown
        end = V((x + np.cos(a) * r, y + np.sin(a) * r, z + h + .16 * tall))
        out.append(stick(s, [V((x, y, z + h * .8)), V((x + np.cos(a) * r * .5, y + np.sin(a) * r * .5, z + h)), end], thick * .34, bark, r1=thick * .10))
    for k in range(count):
        a, r = q.uniform(0, 6.283), np.sqrt(q.uniform(0, 1)) * .52 * tall * crown
        h = z + tall * (low + .10 + q.uniform(0, .38) * (1 - (r / (.56 * tall * crown)) ** 2))
        size = tall * q.uniform(.12, .20) * crown
        colour = blossom[k % len(blossom)] if blossom and k % 3 == 0 else leaves[min(2, int((h - z) / tall * 3.2 - 1.2 + q.uniform(0, 1)))]
        out.append(ball(s, (x + np.cos(a) * r, y + np.sin(a) * r, h), (size, size, size * .68), colour, rough=.09, seed=seed * 31 + k))
    return out
