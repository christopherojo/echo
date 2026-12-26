"""What stands in the gaps along Awakening's ways, and the fallen wall one jumps over (the owner's notes N156, N158).

The hidden rail (WK_Rail) runs all round the walkable land; the ruined walls over it are broken in many places, and between two gardens
that nearly touch build.py lays none at all. There one ran against nothing. This looks at the saved scene, finds every stretch of the
rail with nothing to see behind it, and closes it: a garden's wall between the gardens, elsewhere field stones, blossom or boulders.
Blender 4.2, background, after build.py and with the scene built once:  blender -b --factory-startup --python-exit-code 1 -P verge.py
Writes Verge/*.fbx (build.py empties FBX/): WK_Verge_* and WK_Hedge_* in squares, without solids of their own, and WK_Hurdle.
"""
import math
import random
import re
import sys
from pathlib import Path
ROOT = Path(__file__).resolve().parent
sys.path[:0] = [str(ROOT), str(ROOT.parent)]
sys.dont_write_bytecode = True
import bpy
import numpy as np
from scenebody import Scene, Body
from land import *
from scenekit import *

bpy.ops.wm.read_factory_settings(use_empty=True)
random.seed(156)
OUT = next((Path(a[4:]) for a in sys.argv if a.startswith("out=")), ROOT / "Verge")
MASONRY = [lin(h) for h in ("d8c7b0", "c9b7a4", "e3d4bd", "bcab9c", "d0bfa9")]
CRAG = [lin(h) for h in ("b7a6a2", "c5b3a8", "a4949c", "ad9ca0")]
LEAVES = [lin(h) for h in ("6d8a42", "82a04c", "587538")]
WHITES, ROSES, LILAC = ([lin(h) for h in t] for t in (("fbf4ee", "f4e6e6", "fffaf4"), ("f59db4", "f7b3c4", "ee8aa8", "fbcfd8"), ("a98bd8", "8f74c8", "c3a8ea")))
BEAM = [lin(h) for h in ("6d4c38", "7d5a42")]

scene = Scene(str(ROOT.parents[3] / "Assets/Echo/Scenes/Awakening.unity"))
shown = [s for s in scene.shown if not re.search(r"_(Sky|Cloud|Far|Glow|Water|Falls|Verge|Hedge|Hurdle)\w*(:|$)|Blob|Shadow", s[0])]
seen, soil = Body(shown, front_only=False), Body([s for s in shown if "WK_Land" in s[0]], front_only=False)
DOWN = V((0, -1, 0))
def under(x, z, y):
    h = soil.cast(V((x, y + 2.5, z)), DOWN, 40)
    return y + 2.5 - h[0] if h else y - 3
bare = lambda p, out, y, up, far=.55: not seen.cast(V((p[0] - out[0] * .45, y + up, p[1] - out[1] * .45)), V((out[0], 0, out[1])), .45 + far)

# ---- the rail again, as lines of points .25 m apart, and where nothing stands on it -----------------------------------------------------
gx, gz = np.arange(-26, 42, .25), np.arange(-18, 264, .25)
IN, HIGH = on_land(*np.meshgrid(gx, gz))
def lines(pieces):
    key, ends, used = lambda p: (round(p[0] * 50), round(p[1] * 50)), {}, set()
    for i, piece in enumerate(pieces):
        for p in piece:
            ends.setdefault(key(p), []).append(i)
    for i in range(len(pieces)):
        if i in used:
            continue
        used.add(i); line = list(pieces[i])
        for end in (True, False):
            while more := [j for j in ends[key(line[-1] if end else line[0])] if j not in used]:
                used.add(more[0]); a, b = pieces[more[0]]
                nxt = b if key(a) == key(line[-1] if end else line[0]) else a
                line = line + [nxt] if end else [nxt] + line
        yield line
survey = Survey(-26, 42, -18, 264)
inside_of, level_of = (lambda x, z: survey.at(IN, x, z)), (lambda x, z: survey.at(HIGH, x, z))
def spots():
    """Runs of (x, z, outward, level, how far off the land across begins) where one sees nothing."""
    for line in lines([(tuple(a), tuple(b)) for a, b in contour(IN + .06, gx, gz)]):
        run = []
        steps = [q for a, b in zip(line, line[1:]) if math.dist(a, b) > 1e-6 for q in ((((a[0] + b[0]) / 2, (a[1] + b[1]) / 2), math.dist(a, b), ((b[1] - a[1]) / math.dist(a, b), (a[0] - b[0]) / math.dist(a, b))),)]
        for q in [*steps, None]:
            if q:
                (x, z), long, out = q
                if inside_of(x + out[0] * .2, z + out[1] * .2) > inside_of(x - out[0] * .2, z - out[1] * .2):
                    out = (-out[0], -out[1])
                y = level_of(x, z)
                if math.hypot(x - MILL[0], z - MILL[1]) > MILL_FLOOR and any(bare((x, z), out, y, up) for up in (.3, .6)):
                    across = next((r for r in np.arange(.3, 2.6, .1) if inside_of(x + out[0] * r, z + out[1] * r) > -.06), 9.)
                    run.append((x, z, out, y, across, long)); continue
            if sum(p[5] for p in run) > .45:
                yield run
            run = []

# Another of the same name would be written as "WK_painted.054", which the game knows no paint for.
paint = lambda name: bpy.data.materials.get(name) or material(name, "ffffff")
verge, hedge = Module("WK_Verge", paint("WK_painted")), Module("WK_Hedge", paint("WK_leafy"))
def block(x, y, z, size, yaw, moss=.2, tints=MASONRY, **kw):
    stone(verge, (x, y, z), size, yaw, rough=.045, chips=random.choice((0, 1, 1, 2)), tint=random.choice(tints), bevel=.04, ao=.16, moss=moss, **kw)
def bush(x, y, z, r, bloom):
    for _ in range(int(5 + r * 4)):
        a, q = random.uniform(0, 6.3), random.uniform(0, r * .8)
        lump(hedge, (x + cos(a) * q, y + r * random.uniform(.25, .8), z + sin(a) * q), r * random.uniform(.42, .6), random.choice(LEAVES), squash=.85, n=9, bevel=0, ao=.4)
    for _ in range(int(7 + r * 9)):
        a, q = random.uniform(0, 6.3), random.uniform(0, 1) ** .5 * r
        lump(hedge, (x + cos(a) * q, y + r * (1.35 - .6 * (q / r) ** 2), z + sin(a) * q), random.uniform(.1, .19), random.choice(bloom), squash=.85, n=7, bevel=0, ao=.3)
def boulder(x, y, z, wide, tall, yaw):
    points = [V((cos(a) * wide * .5 * random.uniform(.8, 1), h * tall, sin(a) * .42 * random.uniform(.8, 1))) for h, n in ((-.35, 7), (.35, 8), (.8, 6)) for a in np.arange(n) * 2 * pi / n + random.random()]
    points += [V((random.uniform(-.2, .2) * wide, tall, random.uniform(-.15, .15))) for _ in range(3)]
    put = frame((x, y, z), yaw)
    hull(verge, [put(p) for p in points], random.choice(CRAG), bevel=.06, ao=.3, moss=.35)
def coursed(run, tall):
    """A mended piece of garden wall, coped like its neighbours."""
    at, total, level = [], 0., 0
    for p in run:
        at.append(total); total += p[5]
    pick = lambda s: run[int(np.clip(np.searchsorted(at, s, "right") - 1, 0, len(run) - 1))]
    low = min(under(p[0] + p[2][0] * .5, p[1] + p[2][1] * .5, p[3]) - p[3] for p in run)
    course = max(-3, math.floor(low / .5))
    while course * .5 < tall - .1:
        s = -.35 - random.uniform(0, .4)
        while s < total + .2:
            wide = random.uniform(.75, 1.35); p = pick(s + wide / 2); s += wide
            x, z, out, y, across, _ = p
            off, high = min(.42, across / 2), min(.5, tall - course * .5)
            foot = under(x + out[0] * off, z + out[1] * off, y)
            if y + course * .5 + .5 < foot + .05:
                continue
            yaw = degrees(math.atan2(out[0], out[1]))
            block(x + out[0] * off, y + course * .5 + high / 2, z + out[1] * off, (wide * .985, high * .99, .56), yaw + random.uniform(-1.2, 1.2), .3 if course < 1 else .1)
            if course * .5 + .5 >= tall - .1:
                stone(verge, (x + out[0] * off, y + tall + .05, z + out[1] * off), (wide * 1.02, .13, .72), yaw, rough=.025, chips=1, tint=MASONRY[2], bevel=.035, ao=.05, moss=.12)
        course += 1

runs, count, metres = list(spots()), {"wall": 0, "stones": 0, "blossom": 0, "boulders": 0}, 0.
for run in runs:
    metres += sum(p[5] for p in run)
    x, z, out, y, across, _ = run[len(run) // 2]
    if (abs(z - 44.4) < 2 or abs(z - 62.3) < 2 or abs(z - 80.2) < 2) and y < .3:
        coursed(run, 1.5); count["wall"] += 1                            # between two gardens: this looked like a way through
        continue
    # A run is cut into pieces, each of one kind; what the camera looks over from the south stays below a player's waist.
    k = 0
    while k < len(run):
        want, piece = random.uniform(1.3, 2.6), []
        while k < len(run) and sum(p[5] for p in piece) < want:
            piece.append(run[k]); k += 1
        long = sum(p[5] for p in piece)
        x, z, out, y, across, _ = piece[len(piece) // 2]
        south = max(0., min(1., -out[1] * 1.6))
        brook = y < -.6 and z < 120
        kind = "boulders" if brook else "stones" if 97 < z < 120 else random.choice(("stones", "stones", "blossom", "blossom", "boulders"))
        count[kind] += 1
        if kind == "stones":
            coursed(piece, .95 - .3 * south)
            continue
        s, step = .2, .62 if kind == "blossom" else .8
        while s < long + .1:
            far, q = 0., piece[-1]
            for p in piece:
                far += p[5]
                if far >= s:
                    q = p; break
            x, z, out, y, across, _ = q
            off = min(.52, across / 2)
            px, pz = x + out[0] * off, z + out[1] * off
            foot = under(px, pz, y)
            tall = (1.05 if kind == "blossom" else 1.1) - .35 * south
            if foot < y - .5:                                            # over a drop it stands on a stone that reaches down
                boulder(px, foot - .1, pz, 1.1, y - foot + .1, random.uniform(0, 180))
                foot = y
            if kind == "blossom":
                r = max(.36, tall / 1.6) * random.uniform(.92, 1.08)
                bush(px + out[0] * .1, max(foot, y - .2), pz + out[1] * .1, r, ROSES if z > 118 else WHITES + LILAC[:1])
            else:
                boulder(px, foot - .05, pz, random.uniform(.95, 1.25), max(.55, y + tall * random.uniform(.8, 1.) - foot), degrees(math.atan2(out[0], out[1])) + random.uniform(-14, 14))
            s += step
print(f"[verge] {len(runs)} open stretches, {metres:.0f} m: {count}, stone {verge.tris()} blossom {hedge.tris()} triangles")
for r in sorted(runs, key=lambda r: -sum(p[5] for p in r))[:12]:
    print(f"[verge]   {sum(p[5] for p in r):.1f} m from ({r[0][0]:.1f}, {r[0][1]:.1f}) to ({r[-1][0]:.1f}, {r[-1][1]:.1f})")

# ---- the hurdle: TutorialStretchBuilder's box is 3.1 m wide, .69 deep and .63 high at z 28 ------------------------------------------------
hurdle = Module("WK_Hurdle", bpy.data.materials["WK_painted"])
def lies(at, size, yaw=0., **kw):
    stone(hurdle, at, size, yaw, rough=.045, chips=random.choice((1, 2, 2)), tint=random.choice([CRAG[0], CRAG[2], CRAG[3]]), bevel=.045, ao=.24, moss=.45, **kw)
x = -1.62
for wide in (.86, .7, .92, .78):                                        # the lowest course still lies as it was laid
    lies((x + wide / 2, .15, 28), (wide * .98, .42, .66), random.uniform(-3, 3)); x += wide
x = -1.5
for wide, yaw, roll in ((.62, 6, 3), (.9, -5, -2), (.56, 9, 4), (.84, -7, -3)):
    lies((x + wide / 2, .45, 28.02), (wide * .96, .3, .56), yaw, roll=roll); x += wide
tube(hurdle, (-1.72, .5, 27.72), (1.66, .62, 27.86), .13, .115, BEAM[0], n=8, bevel=.02, ao=.2, jitter=.05)     # a beam of the gate that stood here
for x in (-.95, .2, 1.1):
    tube(hurdle, (x - .035, .5 + (x + 1.72) * .035, 27.79), (x + .035, .5 + (x + 1.72) * .035, 27.79), .142, .142, BRASS, n=8, bevel=.01, ao=0)
for x, r, tint in ((-1.3, .17, 0), (-1.08, .13, 1), (-.55, .1, 2), (.42, .12, 1), (.66, .16, 0), (.86, .11, 3), (1.32, .13, 1)):    # moss and blossom have grown over it
    lump(hurdle, (x, .6 + r * .3, 28.08 + r), r * 1.3, LEAVES[(tint + 1) % 3], squash=.5, n=8, bevel=0, ao=.3)
    lump(hurdle, (x + .05, .64 + r * .3, 28. + r), r * .62, ROSES[tint], squash=.7, n=7, bevel=0, ao=.2)
for x, z, r in ((-1.2, 27.4, .2), (-.35, 27.28, .14), (.62, 27.36, .22), (1.3, 27.3, .15), (.1, 28.62, .2), (-.9, 28.7, .16)):
    stone(hurdle, (x, r * .42, z), (r * 2, r * 1.2, r * 1.6), random.uniform(0, 180), rough=.04, chips=2, tint=random.choice(MASONRY), bevel=.03, moss=.4)

def tiles(module, size=70.):
    parts, k = {}, 0
    for f in module.faces:
        n = len(f)
        key = round(-sum(module.verts[i].y for i in f) / n / size)
        part, index = parts.setdefault(key, (Module(f"{module.name}_{len(parts)}", module.material), {}))
        ring = []
        for i in f:
            if i not in index:
                index[i] = len(part.verts); part.verts.append(module.verts[i])
            ring.append(index[i])
        part.faces.append(ring); part.colors += module.colors[k:k + n]; part.uvs += module.uvs[k:k + n]
        k += n
    return [p for p, _ in parts.values()]
OUT.mkdir(parents=True, exist_ok=True)
for old in OUT.glob("WK_*.fbx"):
    old.unlink()
export(OUT, [*tiles(verge), *tiles(hedge), hurdle])
print("[verge] written to", OUT)
