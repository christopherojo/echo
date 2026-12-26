"""What a saved Unity scene is made of for somebody who walks in it: every solid collider, and everything one sees, in the game's own
coordinates (x east, y up, z north, metres). Read straight from the .unity file and the models, so Unity need not run.

Used by borderwalk.py. A face stops only who comes at its front, as in Unity; where a model has two faces back to back, both count.
"""
import bpy, glob, math, re, struct
from collections import defaultdict
from pathlib import Path
import numpy as np
from mathutils import Matrix, Quaternion, Vector as V
from mathutils.bvhtree import BVHTree

ROOT = Path(__file__).resolve().parents[3]
FLIP = np.array([[-1., 0, 0], [0, 0, 1], [0, -1, 0]])      # Blender's axes to the game's

# ---- the names Unity gives to parts of a model ----------------------------------------------------------------------------------
M64 = (1 << 64) - 1
P1, P2, P3, P4, P5 = 11400714785074694791, 14029467366897019727, 1609587929392839161, 9650029242287828579, 2870177450012600261
rot = lambda x, r: ((x << r) | (x >> (64 - r))) & M64
def xxh64(b):
    n, i = len(b), 0
    step = lambda acc, lane: rot((acc + lane * P2) & M64, 31) * P1 & M64
    if n >= 32:
        v = [(P1 + P2) & M64, P2, 0, -P1 & M64]
        while i <= n - 32:
            for k in range(4):
                v[k] = step(v[k], struct.unpack_from("<Q", b, i)[0]); i += 8
        h = (rot(v[0], 1) + rot(v[1], 7) + rot(v[2], 12) + rot(v[3], 18)) & M64
        for x in v:
            h = ((h ^ step(0, x)) * P1 + P4) & M64
    else:
        h = P5
    h = (h + n) & M64
    while i <= n - 8:
        h = (rot(h ^ step(0, struct.unpack_from("<Q", b, i)[0]), 27) * P1 + P4) & M64; i += 8
    if i <= n - 4:
        h = (rot(h ^ struct.unpack_from("<I", b, i)[0] * P1 & M64, 23) * P2 + P3) & M64; i += 4
    while i < n:
        h = rot(h ^ b[i] * P5 & M64, 11) * P1 & M64; i += 1
    h = (h ^ (h >> 33)) * P2 & M64
    h = (h ^ (h >> 29)) * P3 & M64
    return h ^ (h >> 32)
def file_id(kind, name):
    h = xxh64(f"Type:{kind}->{name}0".encode())
    return h - (1 << 64) if h >> 63 else h

# ---- models -----------------------------------------------------------------------------------------------------------------------
GUIDS, MODELS, KEPT = {}, {}, {}
def guids():
    if not GUIDS:
        for f in glob.glob(str(ROOT / "Assets/**/*.meta"), recursive=True):
            m = re.search(r"guid: (\w+)", open(f, encoding="utf8", errors="ignore").read(300))
            if m:
                GUIDS[m[1]] = f[:-5].replace("\\", "/")
    return GUIDS

def model(path):
    """Every mesh of an .fbx: id -> (name, points, triangles), its front faces the way Unity counts them."""
    if path not in MODELS:
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=path)
        out = {}
        new = [o for o in bpy.data.objects if o not in before]
        for o in new:
            if o.type != "MESH":
                continue
            me = o.data
            me.calc_loop_triangles()
            p = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get("co", p)
            t = np.empty(len(me.loop_triangles) * 3, np.int32); me.loop_triangles.foreach_get("vertices", t)
            m = np.array(o.matrix_world)
            p = p.reshape(-1, 3) @ m[:3, :3].T + m[:3, 3]
            t = t.reshape(-1, 3)
            if np.linalg.det(m[:3, :3]) > 0:
                t = t[:, ::-1]
            name = re.sub(r"\.\d\d\d$", "", me.name)
            out[file_id("Mesh", name)] = (name, p @ FLIP.T, t)
            out.setdefault(file_id("Mesh", re.sub(r"\.\d\d\d$", "", o.name)), out[file_id("Mesh", name)])
        for o in new:
            bpy.data.objects.remove(o, do_unlink=True)
        for me in [me for me in bpy.data.meshes if me.users == 0]:
            bpy.data.meshes.remove(me)
        MODELS[path] = out
    return MODELS[path]

def kept_mesh(path):
    """A mesh the builders wrote as an .asset."""
    if path not in KEPT:
        s = open(path, encoding="utf8").read()
        b = bytes.fromhex(re.search(r"m_IndexBuffer: ([0-9a-f]*)", s)[1])
        t = np.frombuffer(b, np.uint32 if re.search(r"m_IndexFormat: (\d)", s)[1] == "1" else np.uint16).astype(np.int32).reshape(-1, 3)
        n = int(re.search(r"m_VertexCount: (\d+)", s)[1])
        raw = bytes.fromhex(re.search(r"_typelessdata: ([0-9a-f]*)", s)[1])
        if not raw or n == 0:
            KEPT[path] = None
        else:
            # Positions come first in the first stream; its width is what its channels need.
            ch = [tuple(map(int, c)) for c in re.findall(r"- stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)", s)]
            size = {0: 4, 1: 2, 2: 1, 3: 1, 4: 2, 5: 2, 6: 1, 7: 1, 8: 2, 9: 2, 10: 4, 11: 4}
            width = max(o + size[f] * (d & 15) for st, o, f, d in ch if st == 0 and d & 15)
            width = (width + 3) // 4 * 4
            KEPT[path] = (Path(path).stem, np.ndarray((n, 3), np.float32, raw, 0, (width, 4)).copy(), t)
    return KEPT[path]

def cube():
    q = [(x, y, z) for x in (-.5, .5) for y in (-.5, .5) for z in (-.5, .5)]
    return np.array(q), outward(np.array(q), np.array([(0, 1, 3), (0, 3, 2), (4, 5, 7), (4, 7, 6), (0, 1, 5), (0, 5, 4), (2, 3, 7), (2, 7, 6), (0, 2, 6), (0, 6, 4), (1, 3, 7), (1, 7, 5)]))
def outward(p, t):
    n, c = np.cross(p[t[:, 1]] - p[t[:, 0]], p[t[:, 2]] - p[t[:, 0]]), p[t].mean(1) - p.mean(0)
    t = t.copy(); bad = (n * c).sum(1) < 0
    t[bad] = t[bad][:, ::-1]
    return t
def capsule(r, h, axis, sides=10):
    rings = [(-h / 2, 0), (-h / 2 + r * .3, r * .72), (-h / 2 + r, r), (h / 2 - r, r), (h / 2 - r * .3, r * .72), (h / 2, 0)] if h > 2 * r else [(-r, 0), (-r * .7, r * .72), (0, r), (r * .7, r * .72), (r, 0)]
    p, t = [], []
    for y, w in rings:
        for k in range(sides):
            a = 2 * math.pi * k / sides
            q = [w * math.cos(a), y, w * math.sin(a)]
            p.append(q if axis == 1 else [q[1], q[0], q[2]] if axis == 0 else [q[0], q[2], q[1]])
    for i in range(len(rings) - 1):
        for k in range(sides):
            a, b = i * sides + k, i * sides + (k + 1) % sides
            t += [(a, b, b + sides), (a, b + sides, a + sides)]
    return np.array(p), outward(np.array(p), np.array(t))

# ---- the scene ------------------------------------------------------------------------------------------------------------------------
class Scene:
    def __init__(self, path):
        text = open(path, encoding="utf8").read()
        self.docs, self.of = {}, defaultdict(list)
        for d in re.split(r"^--- !u!", text, flags=re.M)[1:]:
            m = re.match(r"(\d+) &(-?\d+)( stripped)?\r?\n(\w+):", d)
            self.docs[m[2]] = (m[4], bool(m[3]), d)
        for i, (kind, bare, d) in self.docs.items():
            g = self.ref(d, "m_GameObject")
            if g and g != "0":
                self.of[g].append(i)
        self.at, self.path_, self.on, self.mods_ = {}, {}, {}, {}
        self.solids, self.shown, self.scripts = [], [], []
        self.read()

    @staticmethod
    def ref(d, key):
        m = re.search(key + r": \{fileID: (-?\d+)", d)
        return m and m[1]
    @staticmethod
    def vec(d, key, n=3):
        m = re.search(key + r": \{x: ([-\d.e]+), y: ([-\d.e]+)(?:, z: ([-\d.e]+))?(?:, w: ([-\d.e]+))?\}", d)
        return [float(v) for v in m.groups() if v is not None] if m else None
    @staticmethod
    def num(d, key, default=None):
        m = re.search(r"\b" + key + r": ([-\d.e]+)", d)
        return float(m[1]) if m else default

    def mods(self, i):
        """What a placed model changes: property -> value, of its root for places; and which parts are switched off."""
        if i not in self.mods_:
            found = defaultdict(dict)
            for target, key, value in re.findall(r"- target: \{fileID: (-?\d+)[^\n]*\n\s+propertyPath: ([^\n]+)\n\s+value: ?([^\n]*)", self.docs[i][2]):
                found[target][key] = value
            root = max(found.values(), key=lambda f: sum(k.startswith("m_LocalPosition") or k.startswith("m_LocalRotation") for k in f), default={})
            self.mods_[i] = root, found
        return self.mods_[i]

    def matrix(self, t):
        """The world place of a Transform; of a placed model's bare one: its root."""
        if t is None or t == "0" or t not in self.docs:
            return Matrix()
        if t not in self.at:
            kind, bare, d = self.docs[t]
            if kind == "PrefabInstance":
                root, _ = self.mods(t)
                f = lambda k, v: float(root.get(k, v) or v)
                local = Matrix.LocRotScale(V([f("m_LocalPosition." + c, 0) for c in "xyz"]), Quaternion([f("m_LocalRotation." + c, float(c == "w")) for c in "wxyz"]), V([f("m_LocalScale." + c, 1) for c in "xyz"]))
                self.at[t] = self.matrix(self.ref(d, "m_TransformParent")) @ local
            elif bare:
                self.at[t] = self.matrix(self.ref(d, "m_PrefabInstance"))
            else:
                x, y, z, w = self.vec(d, "m_LocalRotation")
                self.at[t] = self.matrix(self.ref(d, "m_Father")) @ Matrix.LocRotScale(V(self.vec(d, "m_LocalPosition")), Quaternion((w, x, y, z)), V(self.vec(d, "m_LocalScale")))
        return self.at[t]

    def transform(self, go):
        """A GameObject's Transform, or the placed model it belongs to."""
        for i in self.of.get(go, ()):
            if self.docs[i][0] in ("Transform", "RectTransform"):
                return i
        return self.ref(self.docs[go][2], "m_PrefabInstance") if go in self.docs else None

    def path(self, t):
        if t is None or t == "0" or t not in self.docs:
            return ""
        if t not in self.path_:
            kind, bare, d = self.docs[t]
            if kind == "PrefabInstance":
                name = next((f["m_Name"] for f in self.mods(t)[1].values() if "m_Name" in f), "?")
                self.path_[t] = self.path(self.ref(d, "m_TransformParent")) + "/" + name
            elif bare:
                self.path_[t] = self.path(self.ref(d, "m_PrefabInstance"))
            else:
                go = self.docs.get(self.ref(d, "m_GameObject"))
                self.path_[t] = self.path(self.ref(d, "m_Father")) + "/" + (re.search(r"m_Name: (.*)", go[2])[1].strip() if go else "?")
        return self.path_[t]

    def active(self, t):
        if t is None or t == "0" or t not in self.docs:
            return True
        if t not in self.on:
            kind, bare, d = self.docs[t]
            if kind == "PrefabInstance":
                self.on[t] = self.active(self.ref(d, "m_TransformParent")) and not any(f.get("m_IsActive") == "0" for f in self.mods(t)[1].values())
            elif bare:
                self.on[t] = self.active(self.ref(d, "m_PrefabInstance"))
            else:
                go = self.docs.get(self.ref(d, "m_GameObject"))
                self.on[t] = self.active(self.ref(d, "m_Father")) and not (go and "m_IsActive: 0" in go[2])
        return self.on[t]

    def mesh(self, d):
        m = re.search(r"m_(?:Mesh|SharedMesh): \{fileID: (-?\d+)(?:, guid: (\w+))?", d)
        if not m or not m[2]:
            return None
        path = guids().get(m[2])
        if path is None:
            return ("cube", *cube()) if m[1] == "10202" else None
        if path.endswith(".asset"):
            return kept_mesh(path)
        if path.lower().endswith(".fbx"):
            all_ = model(path)
            return all_.get(int(m[1])) or (next(iter(all_.values())) if len({v[0] for v in all_.values()}) == 1 else print("no such mesh", m[1], path))
        return None

    def put(self, where, name, t, points, tris):
        m = np.array(self.matrix(t))
        p = np.asarray(points, float) @ m[:3, :3].T + m[:3, 3]
        tris = np.asarray(tris)
        where.append((self.path(t) + ("" if self.path(t).endswith("/" + name) or not name else ":" + name), p, tris[:, ::-1] if np.linalg.det(m[:3, :3]) < 0 else tris))

    def read(self):
        own = {}                                  # a placed model's part whose mesh the builder has replaced
        for i, (kind, bare, d) in self.docs.items():
            go = self.ref(d, "m_GameObject")
            t = self.transform(go) if go and go != "0" else None
            if kind == "MonoBehaviour" and t:
                m = re.search(r"m_Script: \{fileID: 11500000, guid: (\w+)", d)
                file = m and guids().get(m[1])
                if file and self.active(t):
                    self.scripts.append((Path(file).stem, self.path(t), self.matrix(t).translation.copy(), d))
            if not kind.endswith("Collider") or t is None or not self.active(t) or "m_IsTrigger: 1" in d or re.search(r"m_Enabled: 0", d):
                continue
            c = self.vec(d, "m_Center") or [0, 0, 0]
            if kind == "BoxCollider":
                p, f = cube(); self.put(self.solids, "", t, p * np.array(self.vec(d, "m_Size")) + c, f)
            elif kind == "MeshCollider":
                got = self.mesh(d)
                if got:
                    self.put(self.solids, got[0], t, got[1], got[2])
                else:
                    print("a mesh collider without a mesh I can read:", self.path(t))
            elif kind in ("CapsuleCollider", "SphereCollider"):
                r = self.num(d, "m_Radius"); p, f = capsule(r, self.num(d, "m_Height", 0), int(self.num(d, "m_Direction", 1)))
                self.put(self.solids, "", t, p + np.array(c), f)
        for i, (kind, bare, d) in self.docs.items():
            if kind == "PrefabInstance":
                src = guids().get(re.search(r"m_SourcePrefab: \{fileID: -?\d+, guid: (\w+)", d)[1], "")
                if not src.lower().endswith(".fbx") or not self.active(i):
                    continue
                off = any(f.get("m_Enabled") == "0" for f in self.mods(i)[1].values())
                changed = [f for f in self.mods(i)[1].values() if "m_Mesh" in f]
                refs = re.findall(r"propertyPath: m_Mesh\n\s+value:[^\n]*\n\s+objectReference: (\{[^}]*\})", d)
                if off:
                    continue
                if refs:
                    for r in refs:
                        got = self.mesh("m_Mesh: " + r)
                        if got:
                            self.put(self.shown, got[0], i, got[1], got[2])
                    if len(refs) >= len({v[0] for v in model(src).values()}):
                        continue
                for name, p, f in {id(v): v for v in model(src).values()}.values():
                    self.put(self.shown, name, i, p, f)
            elif kind == "MeshRenderer" and "m_Enabled: 0" not in d:
                go = self.ref(d, "m_GameObject")
                t = self.transform(go)
                filt = next((self.docs[j][2] for j in self.of.get(go, ()) if self.docs[j][0] == "MeshFilter"), None)
                if filt and self.active(t):
                    got = self.mesh(filt)
                    if got:
                        self.put(self.shown, got[0], t, got[1], got[2])

class Body:
    """Many meshes as one to cast rays at. Rays stop only at fronts."""
    def __init__(self, parts, front_only=True):
        self.names = [n for n, *_ in parts]
        P, F, who, base = [], [], [], 0
        for k, (_, p, f) in enumerate(parts):
            P.append(p); F.append(f + base); who.append(np.full(len(f), k)); base += len(p)
        P, F, who = np.concatenate(P), np.concatenate(F), np.concatenate(who)
        self.trees = []
        if front_only:
            # Two sheets back to back lie in the same place: a ray would find only one of them, so each way of facing has its own tree.
            n = np.cross(P[F[:, 1]] - P[F[:, 0]], P[F[:, 2]] - P[F[:, 0]])
            n[np.abs(n) < 1e-3 * np.abs(n).max(1, keepdims=True)] = 0
            mask = np.where(n[:, 0] != 0, n[:, 0], np.where(n[:, 2] != 0, n[:, 2], n[:, 1])) > 0
            sets = [mask, ~mask]
        else:
            sets = [np.ones(len(F), bool)]
        points = P.tolist()
        for s in sets:
            if s.any():
                self.trees.append((BVHTree.FromPolygons(points, F[s].tolist()), who[s]))
        self.front_only = front_only
    def cast(self, o, d, dist):
        """The nearest: (how far, normal, name)."""
        best = None
        for tree, who in self.trees:
            at, gone = o, 0.
            for _ in range(24):
                h = tree.ray_cast(at, d, dist - gone)
                if h[0] is None:
                    break
                if not self.front_only or h[1].dot(d) < 0:
                    if best is None or gone + h[3] < best[0]:
                        best = gone + h[3], h[1], self.names[who[h[2]]]
                    break
                gone += h[3] + 1e-3
                if gone >= dist:
                    break
                at = o + d * gone
        return best
