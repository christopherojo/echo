"""Walks and jumps through a saved stage everywhere a player can get to, and says where its border is wrong.

  "C:/Program Files/Blender Foundation/Blender 4.2/blender.exe" -b --factory-startup -P Art/Blender/Claude/borderwalk.py -- Highmarch [more stages]

Options behind the stages: open=<regex> takes solids out (gates that open, lifts); start=x,y,z adds a place to start from, which counts
as a way on; water=high or low (Fenlight); rail=<file.fbx> takes a rail from there instead of the scene's; out=<folder> writes a map
of each stage. To try something before it is built: box=x,y,z,x,y,z;... adds solids by two corners, deep=<the same> places that take
who gets there. shut=<regex> keeps gates that are taken out otherwise. most=<n> is how many places it looks at (450000).
Unity need not run, but the stage has to be built: colliders come from the .unity file (scenebody.py).

It says:
  BEYOND  ground outside of what one can simply walk to, whether one gets back from it, and every place where one gets out to it
  TRAP    ground one can get to, but not back from nor on to the next stage, and that neither hurts nor puts anybody back
  FALL    what takes those who go over an edge, and in how many places
  UNSEEN  a wall nobody sees, with ground going on behind it at the same height
On the map: ground grey by height, beyond yellow, traps red, falls orange, unseen walls magenta, starts green, the hidden rail blue.

Nobody jumps from ground too steep to stand on here. The game lets them, and a patient player can hop up nearly every slope with it:
climb=1 looks at that too. to=x,y,z says how one gets to a place (every=1: with each step). What the walk can't see: anything that moves (lifts, rafts, doors, enemies; a lift is only where it was
saved), players standing on each other or on an enemy, being knocked further than a jump goes. Its grid is 0.4 m: gaps narrower than
a player don't count.
"""
import math, re, sys, time
from collections import defaultdict, deque
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
import bpy
from scenebody import *

G = .4                                      # the grid (m)
RADIUS, JUMP, RUN, GRAVITY, FALLING = .4, 1.6, 7., 35., 56.   # Assets/Echo/Config/PlayerMovement.asset
STEEP = .64                                 # a normal lower than this is no place to stand
DOWN, UP = V((0, -1, 0)), V((0, 1, 0))
AROUND = [(1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)]
# Solids that are gone or elsewhere once the players have done their part.
OPEN = r"Move Door .*/(Door|Way Block)|Gate Block|Lift Gate|Memory Seam|Barricade$|Echo Gate|Walled Gate|Thorns|Hurdle$|Mill Gate Ahead|Way (On|Back|Up)\b|Yard Door|Inner Doors|" \
       r"Gate Fight|Court Barrier|/Shut$|Water Barrier|Snow Block|Arch Bars|Crown Gate|Relief Bars|/Gate$|Closed until|Low Wall|Customs Machine|Guard-lord$|Tree Trunk:|/Wagon$|TL_SealedCargo|Dry Reeds|Knot|Way On/"

args = sys.argv[sys.argv.index("--") + 1:]
opt = [a.split("=", 1) for a in args if "=" in a]
stages = [a for a in args if "=" not in a]
get = lambda k, d=None: next((v for a, v in opt if a == k), d)

def corners(name):
    found = [tuple(map(float, q.split(","))) for q in (get(name) or "").split(";") if q]
    return [(tuple(map(min, q[:3], q[3:])), tuple(map(max, q[:3], q[3:]))) for q in found]

def hazards(S):
    """What takes who falls: functions of a place that name what does it."""
    out, deep = [lambda x, y, z: "the depth" if y < -10 else None], []
    v3 = lambda d, key: [tuple(map(float, m)) for m in re.findall(r"\{x: ([-\d.e]+), y: ([-\d.e]+)(?:, z: ([-\d.e]+))\}", re.search(key + r":((?:\n  - \{[^\n]*)*)", d)[1])]
    v2 = lambda d, key: [tuple(map(float, m)) for m in re.findall(r"\{x: ([-\d.e]+), y: ([-\d.e]+)\}", re.search(key + r":((?:\n  - \{[^\n]*)*)", d)[1])]
    config = lambda file, key: float(re.search(key + r": ([-\d.e]+)", (ROOT / "Assets/Echo/Config" / file).read_text())[1])
    for name, path, at, d in S.scripts:
        if name == "OceanWaterHazard":
            split, a, b = S.num(d, "_splitZ"), S.num(d, "_warFrontWaterY"), S.num(d, "_saltcoastWaterY")
            out.append(lambda x, y, z: "the sea" if y < (b if z > split else a) else None)
        elif name == "DeepWater":
            level = S.num(d, "_floor", 0) - config("SaltPans.asset", "DeepDepth")
            out.append(lambda x, y, z: "deep water" if y < level else None)
        elif name == "ValleyDeep":
            level, a, b = S.num(d, "_water"), v3(d, "_from"), v3(d, "_to")
            out.append(lambda x, y, z: "the deep" if y < level or any(p[0] < x < q[0] and p[1] < y < q[1] and p[2] < z < q[2] for p, q in zip(a, b)) else None)
        elif name == "Lagoon":
            level = S.num(d, "_" + get("water", "low")) - config("Fenlight.asset", "WadeDepth")
            high = S.num(d, "_high") - config("Fenlight.asset", "WadeDepth")
            kept = re.search(r"_sinks:((?:\n  - \{[^\n]*)*)", d)
            sinks = [tuple(map(float, re.findall(r"[xyzw]: ([-\d.e]+)", line))) for line in (kept[1].split("\n")[1:] if kept else [])]
            out.append(lambda x, y, z: "the lagoon" if y < (high if any(a < x < b and c < z < e for a, c, b, e in sinks) else level) else None)
        elif name == "SlagField":
            level = S.num(d, "_surface") - .25
            m = re.search(r"_area:\n\s+serializedVersion: 2\n\s+x: ([-\d.e]+)\n\s+y: ([-\d.e]+)\n\s+width: ([-\d.e]+)\n\s+height: ([-\d.e]+)", d)
            ax, az, w, h = map(float, m.groups())
            out.append(lambda x, y, z: "the slag" if y < level and ax < x < ax + w and az < z < az + h else None)
        elif name == "CliffEdge":
            mid, inward = np.array(v3(d, "_middles")), np.array(v2(d, "_inward"))
            def over(x, y, z):
                dx, dz = x - mid[:, 0], z - mid[:, 2]
                far = dx * dx + dz * dz
                far = np.where((y < mid[:, 1] + 5) & (y > mid[:, 1] - 14), far, 1e9)
                k = int(far.argmin())
                return "a cliff edge" if far[k] < 49 and dx[k] * inward[k, 0] + dz[k] * inward[k, 1] < 0 and y < mid[k, 1] - 1.5 else None
            if len(mid):
                out.append(over)
                deep.append(config("Highmarch.asset", "EdgeFallDepth"))
    tried = corners("deep")
    out.append(lambda x, y, z: "a deep to try" if any(a[0] < x < b[0] and a[1] < y < b[1] and a[2] < z < b[2] for a, b in tried) else None)
    def takes(x, y, z, start):
        why = next((r for r in (f(x, y, z) for f in out) if r), None)
        return why or ("a cliff edge" if deep and start - y > deep[0] else None)
    return takes

def clusters(points, near=1.3):
    """Places that belong together, the largest first."""
    grid = defaultdict(list)
    for p in points:
        grid[int(p[0] // near), int(p[2] // near)].append(p)
    out = []
    while grid:
        todo, group = [next(iter(grid))], []
        while todo:
            c = todo.pop()
            if c in grid:
                group += grid.pop(c)
                todo += [(c[0] + a, c[1] + b) for a in (-1, 0, 1) for b in (-1, 0, 1)]
        out.append(group)
    return sorted(out, key=len, reverse=True)
def where(group):
    lo, hi = [min(p[k] for p in group) for k in range(3)], [max(p[k] for p in group) for k in range(3)]
    return f"x {lo[0]:.1f}..{hi[0]:.1f}  z {lo[2]:.1f}..{hi[2]:.1f}  y {lo[1]:.1f}..{hi[1]:.1f}"

def walk(stage):
    began = time.time()
    climb = bool(get("climb"))
    S = Scene(str(ROOT / f"Assets/Echo/Scenes/{stage}.unity"))
    opened, shut = re.compile(OPEN + ("|" + get("open") if get("open") else "")), re.compile(get("shut", "(?!)"))
    gone = lambda name: opened.search(name) and not shut.search(name)
    solids = [s for s in S.solids if not gone(s[0])]
    for a, b in corners("box"):
        p = np.array([(x, y, z) for x in (a[0], b[0]) for y in (a[1], b[1]) for z in (a[2], b[2])], float)
        solids.append(("a box to try", p, np.array([t for q in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)) for t in ((q[0], q[1], q[2]), (q[0], q[2], q[3]))])))
    if get("rail"):
        solids = [s for s in solids if not re.search(r"_Rail\b", s[0])] + [("new rail:" + n, p, f) for n, p, f in {id(v): v for v in model(get("rail")).values()}.values()]
    print(f"[{stage}] taken away:", ", ".join(sorted({s[0].split("/")[-1] for s in S.solids if gone(s[0])})) or "nothing")
    body = Body(solids)
    seen_ = Body([s for s in S.shown if not re.search(r"_(Sky|Cloud|Far|Glow|Light|Water|Mist|Sea|Shafts|Haze|Afloat|Falls)\w*(:|$)|Blob|Shadow", s[0])], front_only=False)
    takes = hazards(S)
    cast = body.cast

    def floor(x, y, z, far=60.):
        h = cast(V((x, y, z)), DOWN, far)
        return (y - h[0], h[1].y) if h else (-99., 1.)
    def free(x0, z0, x1, z1, y, stop=.36):
        d = V((x1 - x0, 0, z1 - z0)); l = d.length; d /= l; s = V((-d.z, 0, d.x))
        for o, more in ((0, stop), (-.33, .2), (.33, .2)):
            for h in (.36, .95, 1.65):
                if cast(V((x0, y + h, z0)) + s * o, d, l + more):
                    return False
        return True

    sides = [V((math.cos(a * math.pi / 4), 0, math.sin(a * math.pi / 4))) for a in range(8)]
    def fits(x, z, y):
        return not cast(V((x, y + .4, z)), UP, 1.35) and not any(cast(V((x, y + 1., z)), d, .29) for d in sides)

    # ---- where one starts, and what counts as having got on
    starts = []
    def begin(x, z, y=None, name=""):
        f = floor(x, 60. if y is None else y + 1.2, z, 160.)
        if y is None:                       # the place's height isn't known: under a roof look again further down
            for top in (40, 30, 24, 18, 12, 8, 5, 3):
                g = floor(x, top, z, 160.)
                if g[0] > -9 and g[1] > .8: f = g
        if f[0] > -90:
            starts.append((round(x / G), round(z / G), f[0], f[1], name))
        else:
            print(f"[{stage}] no ground at the start {name} {x:.1f} {z:.1f}")
    for name, path, at, d in S.scripts:
        if name == "PlayerJoinManager":
            t = S.ref(d, "_spawnPoint")
            p = S.matrix(t).translation if t in S.docs else at
            begin(p.x, p.z, p.y, "spawn")
        elif name in ("Checkpoint", "FireSpot"):
            begin(at.x, at.z, at.y, path.split("/")[-1])
    for a, v in opt:
        if a == "start":
            x, y, z = map(float, v.split(",")); begin(x, z, y, "given")

    # The hidden rail as lines on the map, with its foot and its head.
    lines = {}
    whole = [("", p, f) for p, f in ((p, f) for name in ("HM_Rail", "BP_Rail") if any(name in s[0] for s in solids)
        for _, (_, p, f) in list(model(str(next((ROOT / "Assets/Echo/Art").rglob(name + ".fbx")))).items())[:1])]
    for n_, p, f in whole or [s for s in solids if re.search(r"_(Rail|Edge)\b|new rail", s[0])]:
        nrm = np.cross(p[f[:, 1]] - p[f[:, 0]], p[f[:, 2]] - p[f[:, 0]])
        for q in p[f[np.abs(nrm[:, 1]) < .3 * np.linalg.norm(nrm, axis=1)]]:
            a = q[0]; b = q[np.argmax(((q[:, [0, 2]] - a[[0, 2]]) ** 2).sum(1))]
            a, b = sorted(((round(float(a[0]), 2), round(float(a[2]), 2)), (round(float(b[0]), 2), round(float(b[2]), 2))))
            lo, hi = lines.get((a, b), (99., -99.))
            lines[a, b] = min(lo, q[:, 1].min()), max(hi, q[:, 1].max())
    near = defaultdict(list)
    for (a, b), (lo, hi) in lines.items():
        for i in range(int(min(a[0], b[0]) // 2), int(max(a[0], b[0]) // 2) + 1):
            for k in range(int(min(a[1], b[1]) // 2), int(max(a[1], b[1]) // 2) + 1): near[i, k].append((a, b, lo, hi))
    def crossed(x, z, x1, z1, y):
        side = lambda a, b, c, d: (b[0] - a[0]) * (d - a[1]) - (b[1] - a[1]) * (c - a[0])
        for cell in {(int(x // 2), int(z // 2)), (int(x1 // 2), int(z1 // 2))}:
            for a, b, lo, hi in near.get(cell, ()):
                if lo - .5 < y < hi + 3 and side(a, b, x, z) * side(a, b, x1, z1) < 0 and side((x, z), (x1, z1), *a) * side((x, z), (x1, z1), *b) < 0:
                    return lo, hi
    # First everything one can simply walk to; what takes a jump, a drop or going past the rail comes after it.
    cells, back, falls, came, hops = {}, defaultdict(list), defaultdict(list), {}, []
    queue, later, plain = deque(), deque(), set()
    def key(i, k, y): return i, k, round(y / .5)
    def add(i, k, y, ny, frm, strict):
        at = key(i, k, y)
        if at not in cells:
            for near in (key(i, k, y - .25), key(i, k, y + .25)):
                if near in cells: at = near
        if at not in cells:
            easy = frm is None or frm in plain and abs(y - cells[frm][0]) < .45 and max(abs(i - frm[0]), abs(k - frm[1])) == 1 \
                and not crossed(frm[0] * G, frm[1] * G, i * G, k * G, cells[frm][0])
            if easy: plain.add(at)
            cells[at], came[at] = (y, ny), frm
            (queue if easy else later).append(at)
        elif at not in plain and frm in plain and abs(y - cells[frm][0]) < .45 and max(abs(i - frm[0]), abs(k - frm[1])) == 1 \
                and not crossed(frm[0] * G, frm[1] * G, i * G, k * G, cells[frm][0]):
            plain.add(at); came[at] = frm; queue.append(at)
        if frm is not None: back[at].append((frm, strict))
    for i, k, y, ny, _ in starts: add(i, k, y, ny, None, True)
    turns = [(math.cos(a * math.pi / 8), math.sin(a * math.pi / 8)) for a in range(16)]
    def land(frm, x, y, z, x1, z1, y1, ny, strict):
        why = takes(x1, y1, z1, y)
        if why:
            falls[why].append((x, y, z, x1, y1, z1))
            return
        i1, k1 = round(x1 / G), round(z1 / G)
        gx, gz = i1 * G - x1, k1 * G - z1
        if abs(gx) + abs(gz) > .01 and not free(x1, z1, i1 * G, k1 * G, y1 + .1, .3): return
        if key(i1, k1, y1) not in cells and not fits(i1 * G, k1 * G, y1): return
        add(i1, k1, y1, ny, frm, strict)
    while (queue or later) and len(cells) < int(get("most", 450000)):
        at = (queue or later).popleft()
        i, k, _ = at
        (y, ny), x, z = cells[at], i * G, k * G
        steep, edge = ny < STEEP, False
        for di, dk in AROUND:
            x1, z1 = (i + di) * G, (k + dk) * G
            for lift in (0., .8, JUMP):
                if lift and cast(V((x, y + .4, z)), UP, 1.35 + lift): break     # a ceiling
                if not free(x, z, x1, z1, y + lift): continue
                y1, n1 = floor(x1, y + lift + .4, z1)
                if steep and not climb and y1 > y + .05:
                    hops.append((at, key(i + di, k + dk, y1))); break
                edge |= y1 < y - .7
                land(at, x, y, z, x1, z1, y1, n1, not steep or y1 <= y + .05); break
        if edge and (climb or not steep):
            # Over a gap: up for 0.3 s and down again, at a run.
            for dx, dz in turns:
                px, pz, py, t = x, z, y, 0.
                up = math.sqrt(2 * GRAVITY * JUMP) / GRAVITY
                while t < 1.6:
                    t += .07
                    ny_ = y + (math.sqrt(2 * GRAVITY * JUMP) * t - GRAVITY * t * t / 2 if t < up else JUMP - FALLING * (t - up) ** 2 / 2)
                    qx, qz = px + dx * RUN * .07, pz + dz * RUN * .07
                    if not free(px, pz, qx, qz, min(py, ny_), .3): break
                    f = floor(qx, max(py, ny_) + .3, qz)
                    px, pz = qx, qz
                    if t > up and f[0] >= ny_ - .05:
                        land(at, x, y, z, px, pz, f[0], f[1], not steep); break
                    py = ny_
                    if py < -14:
                        land(at, x, y, z, px, pz, -99., 1., True); break
    for frm, to in hops:
        if to in cells: back[to].append((frm, False))
    print(f"[{stage}] {len(cells)} places reached from {len(starts)} starts in {time.time() - began:.0f} s" + (" (stopped there)" if queue or later else ""))

    # ---- traps: against the way, from where the stage goes on
    good_from = [key(i, k, y) for i, k, y, _, _ in starts]
    gates = [d for name, _, _, d in S.scripts if name == "StageExit"]
    for d in gates:
        m = re.search(r"serializedVersion: 2\n\s+x: ([-\d.e]+)\n\s+y: ([-\d.e]+)\n\s+width: ([-\d.e]+)\n\s+height: ([-\d.e]+)", d)
        if m:
            x0, z0, w, h = map(float, m.groups())
            inside = [c for c in cells if x0 <= c[0] * G <= x0 + w and z0 <= c[1] * G <= z0 + h]
            print(f"[{stage}] the way out at x {x0:.1f}..{x0 + w:.1f} z {z0:.1f}..{z0 + h:.1f}: {'reached' if inside else 'NOT REACHED'}")
            good_from += inside
    def ways(strict):
        good, todo = set(), [c for c in good_from if c in cells]
        while todo:
            c = todo.pop()
            if c in good: continue
            good.add(c)
            todo += [f for f, s in back[c] if s or not strict]
        return good
    loose, tight = ways(False), ways(True)
    order = {c: n for n, c in enumerate(cells)}
    at = lambda c: (c[0] * G, cells[c][0], c[1] * G, c)
    traps, maybe, beyond = [at(c) for c in cells if c not in loose], [at(c) for c in cells if c in loose and c not in tight], [at(c) for c in cells if c not in plain]
    def how(c):
        if c in plain:                      # on foot all the way: where that way leads, every four metres
            line = [c]
            while came[line[-1]] is not None: line.append(came[line[-1]])
            return "walking " + " ".join(f"({c[0] * G:.1f}, {cells[c][0]:.1f}, {c[1] * G:.1f})" for c in line[::-1][::int(get("every", max(1, len(line) // 12)))] + line[:1])
        steps, last = [], None
        while c is not None and len(steps) < 40:
            f = came[c]
            if f is None: break
            if c not in plain and (last is None or abs(cells[c][0] - cells[f][0]) > .45 or max(abs(c[0] - f[0]), abs(c[1] - f[1])) > 1 or f in plain):
                steps.append(f"({f[0] * G:.1f}, {cells[f][0]:.1f}, {f[1] * G:.1f}) to ({c[0] * G:.1f}, {cells[c][0]:.1f}, {c[1] * G:.1f})")
            last = c
            if f in plain: break
            c = f
        return (how(f) + "; " if steps and f in plain else "") + "; ".join(reversed(steps))
    for a, v in opt:
        if a == "to":
            x, y, z = map(float, v.split(","))
            c = min(cells, key=lambda c: (c[0] * G - x) ** 2 + (cells[c][0] - y) ** 2 + (c[1] * G - z) ** 2)
            print(f"[{stage}] to ({c[0] * G:.1f}, {cells[c][0]:.1f}, {c[1] * G:.1f}): {how(c)}")
    over = lambda f, c: crossed(f[0] * G, f[1] * G, c[0] * G, c[1] * G, cells[f][0])
    # Outside: what hangs together there without going past the rail, and by which steps one comes into it from anywhere else.
    left, groups = {p[3] for p in beyond}, []
    beside = defaultdict(list)
    for c in left:
        for f, _ in back[c]:
            if f in left and not over(f, c): beside[c].append(f); beside[f].append(c)
    while left:
        todo, group = [left.pop()], []
        while todo:
            c = todo.pop(); group.append(c)
            for o in beside[c]:
                if o in left: left.remove(o); todo.append(o)
        groups.append(group)
    big = [g for g in sorted(groups, key=len, reverse=True) if len(g) * G * G >= 12]
    outside = {c for g in big for c in g}
    for g in big[:int(get("list", 10))]:
        inside = set(g)
        gates = [(*at(f)[:3], at(c), len(over(f, c) or ())) for c in g for f, s in back[c] if f not in inside and (s or climb) and f not in outside]
        stay = sum(c not in tight for c in g) / len(g)
        print(f"[{stage}] BEYOND: {len(g) * G * G:.0f} m2  {where([at(c) for c in g])}  {stay:.0%} without a way back")
        for l in clusters(gates, .9)[:int(get("list", 10)) * 2]:
            p = min(l, key=lambda p: abs(p[1] - p[3][1]))
            print(f"[{stage}]    out at {len(set((q[0], q[2]) for q in l))} places  {where(l)}  such as ({p[0]:.1f}, {p[1]:.1f}, {p[2]:.1f}) to ({p[3][0]:.1f}, {p[3][1]:.1f}, {p[3][2]:.1f})"
                  + (", past the rail" if any(q[4] for q in l) else ", no rail there"))
    for label, some in (("TRAP", traps), ("TRAP but for hopping up steep ground", maybe)):
        for g in [g for g in clusters(some) if len(g) * G * G >= .9][:int(get("list", 10))]:
            print(f"[{stage}] {label}: {len(g) * G * G:.1f} m2  {where(g)}")
    for why, list_ in falls.items():
        parts = clusters(list_)
        print(f"[{stage}] FALL into {why}: {len(set((round(p[0] / G), round(p[2] / G)) for p in list_))} places in {len(parts)} stretches; " + "; ".join(where(g) for g in parts[:int(get("list", 10))]))

    # ---- unseen walls with ground behind them
    unseen = []
    for c in tight & plain:
        (y, ny), x, z = cells[c], c[0] * G, c[1] * G
        if ny < .8: continue
        for dx, dz in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            d = V((dx, 0, dz))
            h = cast(V((x, y + 1.0, z)), d, .8)
            if not h or h[1].y > .5 or cast(V((x, y + .5, z)), d, .3): continue
            if any(seen_.cast(V((x, y + up, z)) + V((dz, 0, dx)) * aside, d, h[0] + .9) for up in (.3, .6, .9, 1.4) for aside in (-.5, -.25, 0, .25, .5)): continue
            last, on = y, True
            for far in (.4, .9, 1.4, 2.):
                p = V((x, y + 1.2, z)) + d * (h[0] + far)
                f = seen_.cast(p, DOWN, 2.4)
                if not f or abs(p.y - f[0] - last) > .35: on = False; break
                last = p.y - f[0]
            if on: unseen.append((x + dx * h[0], y, z + dz * h[0], h[2]))
    for g in clusters(unseen)[:int(get("list", 10))]:
        if len(g) >= 6:
            names = sorted({p[3].split("/")[-1] for p in g})
            print(f"[{stage}] UNSEEN {len(set((round(p[0] / G), round(p[2] / G)) for p in g)) * G:.1f} m  {where(g)}  {', '.join(names[:4])}")

    if get("out"):
        xs, zs = [c[0] for c in cells], [c[1] for c in cells]
        x0, z0, n = min(xs) - 6, min(zs) - 6, 3
        w, h = (max(xs) - x0 + 6), (max(zs) - z0 + 6)
        pic = np.ones((h, w, 4), np.float32); pic[..., :3] = .08
        ys = np.array([v[0] for v in cells.values()]); low, high = np.percentile(ys, 1), max(np.percentile(ys, 99), np.percentile(ys, 1) + 1)
        def dot(x, z, c):
            a, b = round(x / G) - x0, round(z / G) - z0
            if 0 <= a < w and 0 <= b < h: pic[b, a, :3] = c
        for c, (y, _) in sorted(cells.items(), key=lambda p: p[1][0]): dot(c[0] * G, c[1] * G, [.25 + .6 * min(1, max(0, (y - low) / (high - low)))] * 3)
        for n_, p, f in solids:
            if re.search(r"_(Rail|Edge)\b|new rail", n_):
                for a, b in zip(p[f[:, 0]], p[f[:, 1]]):
                    for t in np.linspace(0, 1, 4): q = a + (b - a) * t; dot(q[0], q[2], (.15, .35, 1))
        for list_ in falls.values():
            for p in list_: dot(p[0], p[2], (1, .55, 0))
        for p in maybe: dot(p[0], p[2], (.75, .45, .3))
        for p in beyond: dot(p[0], p[2], (.35 + .4 * min(1, max(0, (p[1] - low) / (high - low))),) * 2 + (.1,))
        for p in traps: dot(p[0], p[2], (1, 0, 0))
        for p in unseen: dot(p[0], p[2], (1, 0, 1))
        for i, k, *_ in starts: dot(i * G, k * G, (0, 1, 0)); dot((i + 1) * G, k * G, (0, 1, 0)); dot(i * G, (k + 1) * G, (0, 1, 0))
        big = np.repeat(np.repeat(pic, n, 0), n, 1)
        img = bpy.data.images.new(stage, big.shape[1], big.shape[0]); img.pixels.foreach_set(big.ravel())
        img.filepath_raw = str(Path(get("out")) / f"{stage}{get('tag', '')}.png"); img.file_format = "PNG"; img.save()
        print(f"[{stage}] map: 1 pixel = {G / n:.3f} m, its lower left corner is x {x0 * G:.1f} z {z0 * G:.1f}")
    return S, cells

if __name__ == "__main__":
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for stage in stages:
        walk(stage)
