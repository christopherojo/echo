"""Claude's Mill Hare v2: a new mesh shaped from docs/gameplay/48-mill-hare.png, and re-timed clips.

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview]
Proportions are measured off the concept sheet (195 px = 1 m): head slung low, ears swept back, hind legs bending
backward at a gold hock. Same 17 bone names as ChatGPT's OrchardCrossing/MillRun Hare, but different rest positions,
so clips made for that Hare do not fit this one. Everything here is written from scratch; no file of ChatGPT's changes.

Faces -Y, 1 unit = 1 m, 30 fps. Colour comes from one material per surface times a painted vertex colour ("Shade"):
worn light edges, darker undersides and a small per-facet tone, which the game's toon shader multiplies in.
"""
import bpy, bmesh, json, math, random, sys
from pathlib import Path
from mathutils import Vector as V, Matrix
from math import sin, cos, pi, radians

ROOT = Path(__file__).resolve().parent
PREVIEW = "preview" in sys.argv
random.seed(11)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.fps = 30

PALETTE = {  # sRGB hex, the lightest tone of each surface (the vertex colour only darkens)
    "MH2_plate": "d3c0b4", "MH2_wood": "7a564c", "MH2_gold": "dda94f", "MH2_iron": "463739",
    "MH2_stone": "a28f86", "MH2_lilac": "9173b4", "MH2_core": "b44dff", "MH2_eye": "ff3a34", "MH2_spark": "ffe2f6",
}
BONES = {  # name: (head, parent)
    "Root": ((0, 0, 0), None), "Body": ((0, 0, 1.22), "Root"), "Head": ((0, -.90, 1.28), "Body"),
}
for s, tag in ((-1, "L"), (1, "R")):
    BONES["Ear" + tag] = ((s * .165, -1.40, 1.46), "Head")
    for kind, a, k, f in (("Fore", (.58, -.64, 1.18), (.68, -.34, .86), (.70, -1.06, .24)),
                          ("Hind", (.60, .92, 1.38), (.68, 1.44, .88), (.70, 1.00, .24))):
        BONES[kind + tag] = ((s * a[0], a[1], a[2]), "Body")
        BONES[kind + "Shin" + tag] = ((s * k[0], k[1], k[2]), kind + tag)
        BONES[kind + "Paw" + tag] = ((s * f[0], f[1], f[2]), kind + "Shin" + tag)

mats = {}
def linear(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return [x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in c]
for name, h in PALETTE.items():
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*linear(h), 1)
    mats[name] = m
order = list(PALETTE)

# ---- mesh helpers: every part is its own closed, bevelled, convex-ish solid bound to one bone --------------------
parts = []
shell = []          # the armour it loses halfway through the fight: a mesh of its own on the same bones
into = [parts]      # where commit() puts the next part

LIT = V((0, -.35, 1)).normalized()

def commit(bm, mat, bone, bevel=.02, tone=(.80, .94), jitter=.05):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    edge_faces = set()
    if bevel > 0:
        sharp = [e for e in bm.edges if e.is_manifold and e.calc_face_angle(0) > radians(26)]
        done = bmesh.ops.bevel(bm, geom=sharp, offset=bevel, segments=1, affect="EDGES", clamp_overlap=True)
        edge_faces = set(done["faces"])
    layer = bm.loops.layers.color.new("Shade")
    for f in bm.faces:
        up = max(0, min(1, f.normal.dot(LIT) * .5 + .5))
        t = tone[0] + (tone[1] - tone[0]) * up + random.uniform(-jitter, jitter) * .5
        if f in edge_faces:
            t += .07
        t = max(.35, min(1, t))
        for l in f.loops:
            l[layer] = (t, t, t, 1)
        f.smooth = True
    me = bpy.data.meshes.new("part")
    bm.to_mesh(me); bm.free()
    me.materials.append(mats[mat])
    o = bpy.data.objects.new("part", me)
    scene.collection.objects.link(o)
    o.vertex_groups.new(name=bone).add(range(len(me.vertices)), 1, "REPLACE")
    into[0].append(o)
    return o

def hull(points, mat, bone, **kw):
    bm = bmesh.new()
    for p in points:
        bm.verts.new(p)
    r = bmesh.ops.convex_hull(bm, input=bm.verts)
    bmesh.ops.delete(bm, geom=list({g for g in r["geom_interior"] + r["geom_unused"] if isinstance(g, bmesh.types.BMVert)}), context="VERTS")
    bmesh.ops.dissolve_limit(bm, angle_limit=radians(4), verts=bm.verts, edges=bm.edges)
    return commit(bm, mat, bone, **kw)

def mirrored(points):
    return [V(p) for p in points] + [V((-p[0], p[1], p[2])) for p in points]

def side(points, s):
    return [V((p[0] * s, p[1], p[2])) for p in points]

def tube(a, b, ra, rb, mat, bone, n=8, spin=0., **kw):
    a, b = V(a), V(b)
    d = (b - a).normalized()
    x = d.cross(V((0, 0, 1)) if abs(d.z) < .9 else V((0, 1, 0))).normalized()
    y = d.cross(x)
    ring = lambda c, r: [c + (x * cos(spin + 2 * pi * i / n) + y * sin(spin + 2 * pi * i / n)) * r for i in range(n)]
    return hull(ring(a, ra) + ring(b, rb), mat, bone, **kw)

def band(a, b, r, mat, bone, n=10, **kw):
    return tube(a, b, r, r, mat, bone, n=n, **kw)

# The torso's profile along Y: half width, half height, centre height (belly about .72 m, rump top about 2.0 m).
PROFILE = [(-1.02, .30, .30, 1.24), (-.66, .50, .42, 1.22), (-.10, .50, .52, 1.30), (.45, .54, .60, 1.38),
           (.92, .58, .62, 1.40), (1.22, .48, .52, 1.36), (1.42, .28, .34, 1.27)]
def profile(y):
    y = max(PROFILE[0][0], min(PROFILE[-1][0], y))
    for a, b in zip(PROFILE, PROFILE[1:]):
        if a[0] <= y <= b[0]:
            t = (y - a[0]) / (b[0] - a[0]); t = t * t * (3 - 2 * t)
            return [p + (q - p) * t for p, q in zip(a[1:], b[1:])]

def plate(outline, mat="MH2_plate", bone="Body", lift=.03, thick=.075, bevel=.016, tone=(.72, .97), crown=.035, flare=None):
    """A thick armour plate over the torso from an outline of (degrees from the spine, y) corners, so each plate can be
    an irregular cut stone as on the sheet. The middle is crowned; `flare` lifts single corners away from the body."""
    n = len(outline)
    cu = sum(p[0] for p in outline) / n; cy = sum(p[1] for p in outline) / n
    def at(u, y, off):
        w, h, zc = profile(y); r = radians(u)
        nrm = V((sin(r) / w, 0, cos(r) / h)).normalized()
        return V((w * sin(r), y, zc + h * cos(r))) + nrm * off
    bm = bmesh.new()
    rings = []
    for k, off in ((1., lift), (1., lift + thick * .7), (.80, lift + thick), (.42, lift + thick + crown)):
        ring = []
        for i, (u, y) in enumerate(outline):
            extra = (flare[i] if flare else 0) * k
            ring.append(bm.verts.new(at(cu + (u - cu) * k, cy + (y - cy) * k, off + extra)))
        rings.append(ring)
    for a, b in zip(rings, rings[1:]):
        for i in range(n):
            bm.faces.new([a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]])
    bm.faces.new(rings[-1]); bm.faces.new(rings[0][::-1])
    return commit(bm, mat, bone, bevel=bevel, tone=tone)

def both(outline, **kw):
    for s in (-1, 1):
        plate([(u * s, y) for u, y in outline], **kw)

# ---- torso: dark timber frame under overlapping stone plates -------------------------------------------------------
for y0, y1, r in ((-.98, -.40, .92), (-.45, .25, .90), (.2, .85, .90), (.8, 1.40, .92)):
    pts = []
    for y in (y0, (y0 + y1) / 2, y1):
        w, h, zc = profile(y)
        pts += [(w * r * cos(a), y, zc + h * r * sin(a)) for a in [2 * pi * i / 12 for i in range(12)]]
    hull(pts, "MH2_wood", "Body", bevel=.03, tone=(.42, .66))
for s in (-1, 1):   # timber ribs in the gaps
    for y in (-.30, -.05, .22, .48):
        w, h, zc = profile(y)
        pts = [V((s * w * .95 * sin(a), y + .10 * cos(a), zc + h * .95 * cos(a))) for a in (radians(62), radians(88), radians(112), radians(138))]
        for a, b in zip(pts, pts[1:]):
            tube(a, b, .058, .05, "MH2_wood", "Body", n=6, tone=(.55, .82))
# Back: neck collar, shoulder ridge, saddle, then the big rump shell.
plate([(-22, -.98), (22, -.98), (34, -.72), (26, -.40), (-26, -.40), (-34, -.72)], lift=.05, thick=.09)
into[0] = shell
plate([(-24, -.48), (24, -.48), (27, -.18), (20, .06), (-20, .06), (-27, -.18)], lift=.04, thick=.085)
plate([(-20, -.02), (20, -.02), (24, .24), (18, .42), (-18, .42), (-24, .24)], lift=.045, thick=.08)
plate([(-26, .32), (26, .32), (33, .64), (30, .98), (-30, .98), (-33, .64)], lift=.075, thick=.10, crown=.02)
plate([(-28, .94), (28, .94), (40, 1.14), (36, 1.36), (-36, 1.36), (-40, 1.14)], lift=.06, thick=.10, crown=.02)
both([(24, -1.00), (66, -.98), (84, -.72), (76, -.44), (40, -.38), (30, -.66)], lift=.055, thick=.085)
both([(26, -.44), (52, -.48), (80, -.22), (74, .10), (44, .30), (22, .02)], lift=.05, thick=.10, crown=.03)      # the big slanted flank stone
both([(74, -.10), (98, -.14), (112, .10), (100, .34), (76, .30)], lift=.045, thick=.085)
both([(92, -.44), (118, -.46), (132, -.20), (118, -.02), (98, -.10)], lift=.03, thick=.075)
both([(24, .30), (48, .30), (58, .52), (50, .78), (32, .72)], lift=.06, thick=.095)
both([(112, -.02), (136, -.06), (148, .24), (134, .46), (112, .36)], lift=.03, thick=.075)
both([(38, .98), (70, 1.06), (86, 1.24), (62, 1.38), (42, 1.30)], lift=.05, thick=.085)
into[0] = parts
# What burns under the armour: a spine of light and three ribs of it a side, over the timber and under the plates.
for y0, y1 in ((-.42, -.12), (-.06, .24), (.30, .62), (.68, 1.00), (1.06, 1.30)):
    a, b = (V((0, y, profile(y)[2] + profile(y)[1] * .90)) for y in (y0, y1))
    tube(a, b, .075, .075, "MH2_core", "Body", n=6, tone=(1, 1), jitter=.0)
for s in (-1, 1):
    for y in (-.18, .10, .36):
        w, h, zc = profile(y)
        pts = [V((s * w * .92 * sin(a), y, zc + h * .92 * cos(a))) for a in (radians(24), radians(44), radians(64), radians(84))]
        for a, b in zip(pts, pts[1:]):
            tube(a, b, .042, .034, "MH2_core", "Body", n=6, bevel=0, tone=(1, 1), jitter=.0)
# Breast, belly and stern.
plate([(150, -.98), (210, -.98), (222, -.70), (206, -.44), (154, -.44), (138, -.70)], lift=.03, thick=.08)
plate([(154, -.40), (206, -.40), (212, -.10), (200, .16), (160, .16), (148, -.10)], lift=.02, thick=.07)
plate([(156, .20), (204, .20), (208, .46), (196, .70), (164, .70), (152, .46)], lift=.02, thick=.07)
hull(mirrored([(.23, 1.40, 1.66), (.19, 1.34, 1.84), (.27, 1.44, 1.42), (.17, 1.56, 1.28), (.15, 1.50, 1.62), (.12, 1.40, 1.86), (.22, 1.30, 1.40)]), "MH2_plate", "Body", bevel=.022)
both([(98, 1.16), (128, 1.10), (142, 1.28), (122, 1.40), (100, 1.38)], lift=.03, thick=.08)
hull(mirrored([(.10, 1.46, 1.26), (.15, 1.56, 1.12), (.10, 1.66, .96), (.06, 1.62, .86), (.12, 1.44, .92), (.06, 1.68, 1.12)]), "MH2_plate", "Body", bevel=.02)

# ---- neck and head: low, narrow and sharp; the mask is pitched so the brow glares --------------------------------
for x, z in ((0, 1.40), (.17, 1.30), (-.17, 1.30), (.11, 1.14), (-.11, 1.14)):
    tube((x * 1.6, -.62, z), (x, -1.34, z - .04), .14, .11, "MH2_wood", "Head", n=7, tone=(.45, .7))
hull(mirrored([(.10, -1.02, 1.62), (.26, -.94, 1.55), (.36, -1.0, 1.34), (.20, -1.26, 1.60), (.32, -1.24, 1.40), (.10, -1.30, 1.62)]), "MH2_plate", "Head", bevel=.022)
hull(mirrored([(.36, -.98, 1.30), (.34, -.96, 1.06), (.20, -1.02, .92), (.30, -1.28, 1.24), (.26, -1.26, 1.04), (.16, -1.24, .94)]), "MH2_plate", "Head", bevel=.022, tone=(.6, .85))
# Mask: nose, bridge, brow, crown, cheeks.
hull(mirrored([(.035, -1.86, .905), (.050, -1.84, .975), (.075, -1.76, 1.165), (.185, -1.62, 1.36), (.10, -1.47, 1.585),
               (.255, -1.36, 1.50), (.335, -1.38, 1.28), (.315, -1.45, 1.10), (.135, -1.70, .945), (.25, -1.20, 1.14)]),
     "MH2_plate", "Head", bevel=.018, tone=(.70, .92))
hull(mirrored([(.018, -1.880, .960), (.030, -1.795, 1.170), (.072, -1.665, 1.375), (.060, -1.505, 1.610), (.018, -1.40, 1.665), (.03, -1.60, 1.30)]),
     "MH2_plate", "Head", bevel=.010, tone=(.88, 1.0))
hull(mirrored([(.030, -1.835, .885), (.11, -1.68, .915), (.25, -1.42, 1.04), (.25, -1.26, 1.06), (.10, -1.66, .895)]), "MH2_iron", "Head", bevel=0, tone=(.6, .8))
hull(mirrored([(.028, -1.805, .868), (.035, -1.775, .822), (.10, -1.60, .800), (.11, -1.63, .880), (.21, -1.34, .88), (.24, -1.36, 1.01), (.12, -1.18, .90)]), "MH2_plate", "Head", bevel=.013, tone=(.62, .85))
hull(mirrored([(.026, -1.895, .925), (.040, -1.868, .962), (.034, -1.865, .885), (.018, -1.85, .985)]), "MH2_iron", "Head", bevel=.006)
for s, tag in ((-1, "L"), (1, "R")):
    # Socket, slanted eye, heavy brow over it.
    hull(side([(.085, -1.775, 1.075), (.315, -1.475, 1.300), (.335, -1.450, 1.140), (.205, -1.655, 1.005), (.17, -1.45, 1.15)], s), "MH2_iron", "Head", bevel=0, tone=(.45, .55))
    hull(side([(.112, -1.765, 1.060), (.300, -1.510, 1.250), (.326, -1.480, 1.180), (.232, -1.645, 1.045), (.17, -1.5, 1.14)], s), "MH2_eye", "Head", bevel=0, tone=(1, 1), jitter=0)
    hull(side([(.190, -1.700, 1.115), (.235, -1.640, 1.165), (.245, -1.640, 1.120), (.215, -1.690, 1.085)], s), "MH2_spark", "Head", bevel=0, tone=(1, 1), jitter=0)
    hull(side([(.050, -1.830, 1.085), (.095, -1.800, 1.080), (.215, -1.655, 1.265), (.365, -1.385, 1.350), (.400, -1.180, 1.560), (.235, -1.420, 1.490), (.105, -1.660, 1.330)], s), "MH2_plate", "Head", bevel=.013, tone=(.80, 1.0))
    # Cheek blades swept back past the jaw, two a side.
    hull(side([(.250, -1.560, 1.020), (.180, -1.580, .925), (.350, -1.375, 1.130), (.440, -1.020, 1.290), (.350, -1.200, 1.000), (.25, -1.34, .95)], s), "MH2_plate", "Head", bevel=.013, tone=(.70, .95))
    hull(side([(.330, -1.330, 1.340), (.300, -1.300, 1.480), (.450, -.960, 1.640), (.385, -1.060, 1.420), (.30, -1.16, 1.36)], s), "MH2_plate", "Head", bevel=.012, tone=(.76, .98))

    # ---- ears: thick gold blades on timber stems, swept back 31 degrees ----------------------------------------
    base = V((s * .165, -1.40, 1.46))
    axis = V((s * .085, .61, 1)).normalized(); across = V((1, 0, 0)); across = (across - axis * across.dot(axis)).normalized()
    depth = axis.cross(across).normalized(); depth = depth if depth.y > 0 else -depth
    E = lambda x, d, h: base + axis * h + across * x * s + depth * d       # x>0 is outward, d>0 is behind
    b = "Ear" + tag
    tube(E(0, 0, -.12), E(0, 0, .08), .12, .095, "MH2_iron", b, n=9, tone=(.6, .85))
    tube(E(0, 0, .04), E(0, 0, .13), .105, .10, "MH2_gold", b, n=9, bevel=.014, tone=(.7, .95))
    hull([E(x * w, d * t, h) for h, w, t in ((.08, .062, .062), (.55, .070, .080), (.88, .10, .105)) for x in (-1, 1) for d in (-1, 1)], "MH2_wood", b, bevel=.016, tone=(.66, .98))
    # Brass edge running up the outer side of the stem into the blade.
    hull([E(x, d, h) for h, x0, x1, t in ((.12, .045, .085, .04), (.62, .055, .115, .05), (.92, .08, .19, .05)) for x in (x0, x1) for d in (-t, t)], "MH2_gold", b, bevel=.012, tone=(.66, .92))
    turn = radians(40)
    B = lambda x, d, h: E(x * cos(turn) + d * sin(turn), x * sin(turn) - d * cos(turn), h)
    rim = [(.60, .03, .03), (.90, .235, .050), (.98, .240, .062), (1.40, .165, .055), (1.82, .058, .036), (1.90, .018, .022)]
    hull([B(x * w, d * t * k, h) for h, w, t in rim for x in (-1, 1) for d in (-1, 1) for k in (.45,)] +
         [B(x * w * .66, d * t, h) for h, w, t in rim for x in (-1, 1) for d in (-1, 1)], "MH2_gold", b, bevel=.012, tone=(.58, .80))
    for d in (-1, 1):   # a raised lighter panel on both faces
        inner = [(.76, .022, .052), (.955, .138, .072), (1.02, .140, .074), (1.40, .092, .066), (1.74, .026, .046)]
        hull([B(x * w * k, d * (t + e), h) for h, w, t in inner for x in (-1, 1) for k, e in ((1, -.03), (.86, .014))], "MH2_gold", b, bevel=.010, tone=(.92, 1.0))

# ---- legs ----------------------------------------------------------------------------------------------------------
def dome(centre, radii, mat, bone, n=1, turn=0., keep=None, **kw):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=n, radius=1)
    c, sn = cos(turn), sin(turn)
    pts = []
    for v in bm.verts:
        x, y, z = v.co
        if keep and not keep(x, y, z):
            continue
        y, z = y * radii[1], z * radii[2]
        pts.append(V((x * radii[0], y * c - z * sn, y * sn + z * c)) + V(centre))
    bm.free()
    return hull(pts, mat, bone, **kw)

def arc_plate(c, s, r0, r1, a0, a1, x0, x1, bone, n=4, mat="MH2_plate", tone=(.66, .97)):
    """A curved shell plate round a side disc, in the YZ plane (a in degrees, 0 = rear, 90 = up). It is widest against
    the body and slopes down to a lip over the ring."""
    bm = bmesh.new(); rows = []
    for i in range(n + 1):
        a = radians(a0 + (a1 - a0) * i / n)
        k = .93 if i in (0, n) else 1
        rows.append([bm.verts.new(c + V((s * x, cos(a) * r, sin(a) * r))) for r, x in
                     ((r0, x0), (r0, x1 - .03), (r0 + .02, x1 * k), (r0 + (r1 - r0) * .55 * k, x1 * .92 * k), (r1 * k, x1 * .30), (r1 * 1.05 * k, x0))])
    m = len(rows[0])
    for a, b in zip(rows, rows[1:]):
        for j in range(m):
            bm.faces.new([a[j], a[(j + 1) % m], b[(j + 1) % m], b[j]])
    bm.faces.new(rows[0][::-1]); bm.faces.new(rows[-1])
    return commit(bm, mat, bone, bevel=.016, tone=tone)

for s, tag in ((-1, "L"), (1, "R")):
    for kind in ("Fore", "Hind"):
        hip, knee, foot = (V(BONES[kind + part + tag][0]) for part in ("", "Shin", "Paw"))
        rear = kind == "Hind"
        b, bs, bp = kind + tag, kind + "Shin" + tag, kind + "Paw" + tag
        r = .19 if rear else .17
        tube(hip, knee, r * 1.2, r * .68, "MH2_wood", b, n=8, bevel=.018, tone=(.58, .9))
        for off in (V((s * .06, .07, .05)), V((s * .07, -.06, -.04))):
            tube(hip + off * 1.4, knee + off * .7, r * .55, r * .36, "MH2_wood", b, n=6, tone=(.70, 1.0))
        if rear:
            # Hip: the violet power core in brass and iron rings. Radii and centre follow the sheet.
            c = hip + V((s * .02, .02, .04))
            for x0, x1, rad, mat, tone in ((.0, .13, .47, "MH2_iron", (.62, .85)), (.08, .19, .435, "MH2_gold", (.62, .86)),
                                           (.14, .215, .375, "MH2_iron", (.68, .95)), (.18, .27, .315, "MH2_lilac", (.72, 1.)),
                                           (.25, .285, .250, "MH2_iron", (.6, .8)), (.26, .30, .215, "MH2_lilac", (.8, 1.)), (.28, .325, .165, "MH2_core", (1, 1)), (.31, .335, .085, "MH2_spark", (1, 1))):
                tube(c + V((s * x0, 0, 0)), c + V((s * x1, 0, 0)), rad, rad * .95, mat, b, n=20, bevel=.012, tone=tone, jitter=.02)
            for i in range(8):
                a = 2 * pi * (i + .5) / 8
                q = c + V((s * .205, cos(a) * .345, sin(a) * .345))
                tube(q, q + V((s * .025, 0, 0)), .022, .017, "MH2_gold", b, n=6, bevel=0, tone=(.9, 1.))
            # Rump shell sweeping over the ring, and the cup under it.
            into[0] = shell
            arc_plate(c, s, .43, .62, 78, 150, -.20, .20, b, n=5)
            arc_plate(c, s, .43, .62, 6, 74, -.20, .19, b, n=5)
            into[0] = parts
            arc_plate(c, s, .43, .57, -40, 2, -.20, .16, b, n=3)
            hull([c + V((s * x, y, z)) for x, y, z in ((-.06, -.40, -.20), (.19, -.34, -.22), (.23, -.14, -.34), (.22, .10, -.36), (.16, .32, -.26), (-.06, .36, -.24),
                                                        (-.04, -.26, -.66), (.13, -.20, -.64), (.17, .04, -.68), (.12, .24, -.58), (-.04, .28, -.60))], "MH2_plate", b, bevel=.022, tone=(.66, .95))
            hull([c + V((s * x, y, z)) for x, y, z in ((.215, -.13, -.335), (.24, -.10, -.36), (.235, -.13, -.39), (.235, -.16, -.36), (.2, -.13, -.36))], "MH2_gold", b, bevel=.004, tone=(.9, 1))
        else:
            # Shoulder: a big rounded hood, open below where the arm comes out, and a smaller front lap.
            dome(hip + V((s * .06, .00, .06)), (.21, .37, .36), "MH2_plate", b, n=2, turn=-.25, keep=lambda x, y, z: z > -.42, bevel=.016, tone=(.70, .97))
            dome(hip + V((s * .00, -.20, -.02)), (.22, .27, .34), "MH2_plate", b, n=1, turn=.15, bevel=.02, tone=(.64, .92))
        # Joint: a brass disc each side with an iron pin.
        band(knee + V((-.125, 0, 0)), knee + V((.125, 0, 0)), .105, "MH2_gold", bs, n=12, bevel=.016, tone=(.7, .98))
        band(knee + V((-.15, 0, 0)), knee + V((.15, 0, 0)), .055, "MH2_gold", bs, n=8, bevel=.010, tone=(.9, 1))
        # Shin: cords of timber tapering into a riveted brass cuff.
        d = foot - knee; n = d.normalized()
        tube(knee, knee + d * .95, .120, .095, "MH2_wood", bs, n=8, tone=(.62, .95))
        for off in (V((s * .055, .045, 0)), V((-s * .03, -.055, .0))):
            tube(knee + off, knee + d * .82 + off * .8, .066, .052, "MH2_wood", bs, n=6, tone=(.74, 1.0))
        p = knee + d * .76
        band(p - n * .072, p + n * .072, .168, "MH2_gold", bs, n=14, bevel=.018, tone=(.68, .98))
        for i in range(6):
            a = 2 * pi * (i + .5) / 6; x = n.cross(V((1, 0, 0))).normalized()
            q = p + (V((1, 0, 0)) * cos(a) + x * sin(a)) * .162
            tube(q, q + (q - p).normalized() * .028, .023, .017, "MH2_gold", bs, n=6, bevel=0, tone=(.95, 1))
        # Paw: a timber wrist spreading into four carved stone toes.
        hull([foot + V((x, y, z)) for x, y, z in ((-.13, .17, -.235), (.13, .17, -.235), (-.10, .12, .08), (.10, .12, .08), (-.235, -.17, -.235), (.235, -.17, -.235), (-.20, -.17, -.02), (.20, -.17, -.02), (-.10, -.07, .09), (.10, -.07, .09))],
             "MH2_wood", bp, bevel=.028, tone=(.58, .92))
        for j in range(4):
            x = (j - 1.5) * .122
            reach = -.47 if j in (1, 2) else -.41
            hull([foot + V((x + dx, y, z)) for dx in (-.056, .056) for y, z in ((-.12, -.24), (-.12, .015), (-.27, .02), (reach + .035, -.05), (reach, -.12), (reach + .01, -.24))],
                 "MH2_stone", bp, bevel=.018, tone=(.68, 1.0))

# ---- join and bind -------------------------------------------------------------------------------------------------
def join(pieces, name):
    bpy.ops.object.select_all(action="DESELECT")
    for o in pieces:
        o.select_set(True)
    bpy.context.view_layer.objects.active = pieces[0]
    bpy.ops.object.join()
    whole = bpy.context.object
    whole.name = whole.data.name = name
    bpy.ops.object.material_slot_remove_unused()
    return whole
body = join(parts, "MillHare")
armour = join(shell, "MillHareShell")
rig = bpy.data.objects.new("MillHareRig", bpy.data.armatures.new("MillHareRig"))
scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode="EDIT")
for name, (p, parent) in BONES.items():
    e = rig.data.edit_bones.new(name)
    e.head = V(p); e.tail = e.head + V((0, 0, .13))
    if parent:
        e.parent = rig.data.edit_bones[parent]
bpy.ops.object.mode_set(mode="OBJECT")
for o in (body, armour):
    mod = o.modifiers.new("Pose", "ARMATURE"); mod.object = rig
    o.parent = rig
tris = sum(len(p.vertices) - 2 for o in (body, armour) for p in o.data.polygons)

exec(compile((ROOT / "clips.py").read_text(encoding="utf-8"), "clips.py", "exec"))
exec(compile((ROOT / "output.py").read_text(encoding="utf-8"), "output.py", "exec"))
print("MILLHARE2 tris", tris, "materials", len(body.data.materials), "clips", {k: v[-1][0] for k, v in CLIPS.items()})
