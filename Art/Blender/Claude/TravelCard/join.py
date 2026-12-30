"""
Grows two lands together for a road picture: a piece of the land that is left, cut out along its own road and laid at the
near end of the new land's road, so that both roads are one. Around the seam both grounds bend to one height and mix their
colours in patches; what stands on them moves along. The old land keeps its place left of the seam and in front, and sinks away
behind like the brow of a hill, so that the new land's distance is seen over it.

Plan coordinates are the game's: x east, z north.
"""
from math import atan2

import bmesh
import bpy
import numpy as np
from bpy_extras.object_utils import world_to_camera_view
from mathutils import Matrix, Vector as V
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree

import loosekit

WIDE = 9.                                                   # each ground bends and mixes this far from the seam (m)
FARAWAY = ("sky", "cloud", "far", "glow")


def smooth(t):
    t = np.clip(t, 0, 1)
    return t * t * (3 - 2 * t)


def noise(x, z, size):
    x, z = x / size, z / size
    return (np.sin(x * 1.7 + 1.3 * np.sin(z * 1.1)) + np.sin(z * 2.1 + 1.7 * np.sin(x * .9) + 2) + .6 * np.sin((x + z) * 3.3 + 1)) / 2.6


def kind(o):
    m = next((m for m in o.data.materials if m), None)
    return m.name.split(".")[0].split("_")[-1].rstrip("0123456789") if m else ""


def is_ground(o):
    return "_Land" in o.name or "_Ground" in o.name


def read(mesh):
    co = np.empty(len(mesh.vertices) * 3, np.float32)
    mesh.vertices.foreach_get("co", co)
    return co.reshape(-1, 3).astype(np.float64)


def write(mesh, co):
    mesh.vertices.foreach_set("co", co.astype(np.float32).ravel())
    mesh.update()


def islands(mesh):
    """For each vertex the number of the loose piece it belongs to."""
    n = len(mesh.vertices)
    e = np.empty(len(mesh.edges) * 2, np.int32)
    mesh.edges.foreach_get("vertices", e)
    a, b = e.reshape(-1, 2).T
    label = np.arange(n)
    while True:
        low = np.minimum(label[a], label[b])
        new = label.copy()
        np.minimum.at(new, a, low)
        np.minimum.at(new, b, low)
        new = new[new]
        if (new == label).all():
            break
        label = new
    return np.unique(label, return_inverse=True)[1]


def drop(mesh, gone):
    if gone.any():
        bm = bmesh.new()
        bm.from_mesh(mesh)
        bmesh.ops.delete(bm, geom=[v for v, g in zip(bm.verts, gone) if g], context="VERTS")
        bm.to_mesh(mesh)
        bm.free()


class Joint:
    def __init__(self, new, old, at):
        """The two roads as (x, z, height); `at` is where on the new one the old one ends."""
        k = max(1, round(at * (len(new) - 1)))
        self.q, self.end = new[k], old[-1]
        ahead, came = new[min(k + 2, len(new) - 1)] - new[k - 2 if k > 1 else 0], old[-1] - old[-4]
        self.along = V((ahead.x, ahead.y)).normalized()
        self.yaw = atan2(ahead.y, ahead.x) - atan2(came.y, came.x)
        turn = Matrix.Rotation(self.yaw, 3, "Z")
        # As long a piece of the old road as the piece of the new one that it stands for.
        want, own, back = sum((new[i + 1] - new[i]).length for i in range(k)), 0, []
        for i in range(len(old) - 1, -1, -1):
            if i < len(old) - 1:
                own += (old[i + 1] - old[i]).length
            back.append(self.q + turn @ (old[i] - self.end))
            if own >= want:
                break
        self.points = back[::-1] + new[k + 1:]
        # Beyond the picture's own piece the roads go on, and the ground has to know them there too.
        self.road = np.array([tuple(self.q + turn @ (p - self.end)) for p in old] + [tuple(p) for p in new[k + 1:]])

    def side(self, x, z):
        """How far beyond the seam a place is (m), before it is the old land's."""
        return (x - self.q.x) * self.over.x + (z - self.q.y) * self.over.y + 1.6 * noise(x, z, 5.)

    def road_at(self, x, z):
        d = (x[:, None] - self.road[None, :, 0]) ** 2 + (z[:, None] - self.road[None, :, 1]) ** 2
        i = d.argmin(1)
        return np.sqrt(d[np.arange(len(x)), i]), self.road[i, 2]

    def grow(self, file, eye, ahead, deep, how, scene, cam):
        self.over = (self.along + ahead * how.get("turn", .45)).normalized()
        self.eye, self.ahead, self.far = eye, ahead, deep + how.get("back", 26)
        self.gone = deep + how.get("gone", how.get("back", 26))  # the new land is taken away as far as this on the old one's side
        self.front = how.get("front", 3)                    # the old land's loose pieces begin this far from the camera (m)
        self.beyond = how.get("over", 0)                    # the old land's loose pieces (a bridge's planks) go on this far beyond the seam
        self.posts = how.get("posts")                       # the new land's landing stands on posts in the water (not for a land with trees at the seam)
        self.shore = how.get("shore")                       # the old ground lies no lower than this under its road (m)
        new = [o for o in scene.objects if o.type == "MESH" and not o.hide_render and kind(o) not in ("sky", "cloud", "far", "unseen", "water", "sea", "molten")]
        old = self.fetch(file, how, scene)
        for o in new + old:
            self.settle(o)
        self.old_paint = {m for o in old for m in o.data.materials if m}
        wet = [read(o.data)[:, 2] for o in old if kind(o) in ("water", "sea")]
        self.level = np.median(max(wet, key=len)) if wet else None              # how high the old land's water stands
        if self.shore:
            under = self.surface([o for o in old if is_ground(o)], 90)[0]
            for o in old:
                self.raise_(o, under)
        if how.get("low"):
            under = self.surface([o for o in old if is_ground(o)], 90)[0]
            for o in old:
                self.press(o, under)
        self.heights = [self.surface([o for o in some if is_ground(o)], 26) for some in (new, old)]
        for o in new:
            self.fit(o, False)
        for o in old:
            self.fit(o, True)
        found = [self.stand(p, [o for o in new + old if o.data.vertices]) for p in self.points]
        n = len(found) - 1
        self.points = [V((p.x, p.y, sum(q.z for q in (found[max(0, min(n, i + k))] for k in range(-3, 4))) / 7)) for i, p in enumerate(found)]
        self.clear(new, scene, cam)
        self.clear(old, scene, cam, how.get("clear", .1), .95)

    def stand(self, p, some):
        """The road's own height, now that the ground has moved: on whatever lies there within a step up or down."""
        self.trees = getattr(self, "trees", None) or [BVHTree.FromPolygons([tuple(v.co) for v in o.data.vertices], [tuple(f.vertices) for f in o.data.polygons])
                                                      for o in some if self.close(o)]
        hits = [t.ray_cast(V((-p.x, -p.y, p.z + (.9 if self.level is None else 2.2))), V((0, 0, -1)), 4)[0] for t in self.trees]
        return V((p.x, p.y, max((h.z for h in hits if h), default=p.z)))

    def close(self, o):
        if kind(o) in ("leafy", "cloth", "water", "sea", "glow", "light", "fire"):
            return False
        co, a = read(o.data), np.array([tuple(p) for p in self.points])
        return -co[:, 0].max() < a[:, 0].max() and -co[:, 0].min() > a[:, 0].min() and -co[:, 1].max() < a[:, 1].max() and -co[:, 1].min() > a[:, 1].min()

    def fetch(self, file, how, scene):
        with bpy.data.libraries.load(str(file)) as (source, wanted):
            wanted.objects = list(source.objects)
        turn = Matrix.Translation((-self.q.x, -self.q.y, self.q.z)) @ Matrix.Rotation(self.yaw, 4, "Z") @ Matrix.Translation((self.end.x, self.end.y, -self.end.z))
        old = []
        for o in wanted.objects:
            if o is None:
                continue
            k = kind(o) if o.type == "MESH" else "unseen"
            if o.hide_render or k in (*FARAWAY, "unseen", "molten", "shaft") or (k in ("water", "sea") and not how.get("wet")):
                continue
            scene.collection.objects.link(o)
            old.append(o)
        bpy.context.view_layer.update()
        if how.get("loose"):                                # pieces that the game puts in place itself
            old += loosekit.put(old, **how["loose"])
            old = [o for o in old if not o.hide_render]
        for o in old:
            o.matrix_world = turn @ o.matrix_world
        bpy.context.view_layer.update()
        return old

    def settle(self, o):
        """Every piece its own mesh, in world coordinates."""
        o.data = o.data.copy() if o.data.users > 1 else o.data
        o.data.transform(o.matrix_world)
        o.parent = None
        o.matrix_world = Matrix()

    def raise_(self, o, under):
        """Ground that lay deep below its road becomes a bank just beside it, and what stands there comes up too."""
        co = read(o.data)
        piece = np.arange(len(co)) if is_ground(o) else islands(o.data)
        many = np.bincount(piece)
        x, z = -np.bincount(piece, co[:, 0]) / many, -np.bincount(piece, co[:, 1]) / many
        if is_ground(o):
            y = co[:, 2]
        else:
            hits = [under.ray_cast(V((-a, -b, 400)), V((0, 0, -1)))[0] for a, b in zip(x, z)]
            y = np.array([h.z if h else np.nan for h in hits])
            foot = np.full(len(many), 1e9)
            np.minimum.at(foot, piece, co[:, 2])
            y = np.where(foot > y + 3, np.nan, y)           # what is built into a wall, high over the ground, stays where it is and goes under
        low = self.road_at(x, z)[1] - self.shore
        up = np.where(y < low, (low - y) * .97, 0)
        co[:, 2] += np.nan_to_num(up)[piece]
        write(o.data, co)

    def press(self, o, under):
        """Between the camera and the road the old ground lies no higher than the road, and what stands on it comes down with it."""
        co = read(o.data)
        piece = np.arange(len(co)) if is_ground(o) else islands(o.data)
        many = np.bincount(piece)
        x, z = -np.bincount(piece, co[:, 0]) / many, -np.bincount(piece, co[:, 1]) / many
        hits = [None] * len(x) if is_ground(o) else [under.ray_cast(V((-a, -b, 400)), V((0, 0, -1)))[0] for a, b in zip(x, z)]
        y = co[:, 2] if is_ground(o) else np.array([h.z if h else np.nan for h in hits])
        off, road = self.road_at(x, z)
        near = np.array([tuple(p) for p in self.road])
        i = ((x[:, None] - near[None, :, 0]) ** 2 + (z[:, None] - near[None, :, 1]) ** 2).argmin(1)
        before = (near[i, 0] - x) * self.ahead.x + (near[i, 1] - z) * self.ahead.y     # how much nearer to the camera than the road
        high = road - .12 * np.clip(before - 2, 0, None)
        down = np.where((before > 0) & (y > high), (y - high) * smooth(before / 3), 0)
        co[:, 2] -= np.nan_to_num(down)[piece]
        write(o.data, co)

    def surface(self, grounds, wide=WIDE + 6):
        """The ground near the seam, to ask for its height, and its colours by place."""
        co, faces, spots, start = [], [], [], 0
        for o in grounds:
            mesh = o.data
            c = read(mesh)
            near = np.abs(self.side(-c[:, 0], -c[:, 1])) < wide
            if not near.any():
                continue
            loops = np.empty(len(mesh.loops), np.int32)
            mesh.loops.foreach_get("vertex_index", loops)
            for p in mesh.polygons:
                if near[loops[p.loop_start]]:
                    faces.append([int(v) + start for v in loops[p.loop_start:p.loop_start + p.loop_total]])
            shade = self.shades(mesh, loops)
            spots += [(c[i], shade[i]) for i in np.nonzero(near)[0]]
            co += [tuple(v) for v in c]
            start += len(c)
        tree = KDTree(len(spots))
        for i, (c, _) in enumerate(spots):
            tree.insert((c[0], c[1], 0), i)
        tree.balance()
        return BVHTree.FromPolygons(co, faces) if faces else None, tree, [s for _, s in spots]

    @staticmethod
    def shades(mesh, loops):
        """The paint, one colour a vertex."""
        paint = mesh.color_attributes["Shade"]
        c = np.empty(len(paint.data) * 4, np.float32)
        paint.data.foreach_get("color", c)
        c = c.reshape(-1, 4)
        if paint.domain == "POINT":
            return c
        out, many = np.zeros((len(mesh.vertices), 4)), np.zeros(len(mesh.vertices))
        np.add.at(out, loops, c)
        np.add.at(many, loops, 1)
        return out / np.maximum(many, 1)[:, None]

    def height(self, which, x, z):
        tree = self.heights[which][0]
        out = np.full(len(x), np.nan)
        for i in range(len(x) if tree else 0):
            hit = tree.ray_cast(V((-x[i], -z[i], 400)), V((0, 0, -1)))[0]
            if hit:
                out[i] = hit.z
        return out

    def lift(self, x, z, s, was_old, base=None):
        """How much higher a place comes to lie, so that both grounds meet at the seam."""
        up = np.zeros(len(x))
        i = np.nonzero(np.abs(s) < WIDE)[0]
        if len(i):
            a, b = self.height(0, x[i], z[i]), self.height(1, x[i], z[i])
            own = base[i] if base is not None else (b if was_old else a)
            a, b = np.where(np.isnan(a), b, a), np.where(np.isnan(b), a, b)
            off, road = self.road_at(x[i], z[i])
            both = (a + b) / 2
            # Near the road nothing strays far from it, and at the road it is the road.
            goal = road + (both - road) * smooth((off - 2.6) / 6)
            own = np.where(own > 500, np.nan, own)
            goal = np.where(np.isnan(goal), road, goal)
            own = np.where(np.isnan(own), goal, own)
            up[i] = (goal - own) * smooth(1 - np.abs(s[i]) / WIDE) * smooth((60 - off) / 20)
        if self.level is not None and not was_old and base is not None:
            bank = self.level + .25 + .12 * np.clip(s, 0, 12)  # the new land's shore, with water on this side only
            low = np.clip(bank - (base + up), 0, None)
            up += low * smooth((24 - s) / 10) * (s > -3)
        if was_old:                                         # the brow
            deep = (x - self.eye.x) * self.ahead.x + (z - self.eye.y) * self.ahead.y
            up -= np.clip(deep - (self.far - 9), 0, None) ** 2 * .035
        return up

    def fit(self, o, was_old):
        mesh = o.data
        co = read(mesh)
        x, z = -co[:, 0], -co[:, 1]
        deep = (x - self.eye.x) * self.ahead.x + (z - self.eye.y) * self.ahead.y
        s = self.side(x, z)
        flat = is_ground(o) or kind(o) in ("water", "sea")
        if was_old:
            gone = (s > (8 if kind(o) in ("water", "sea") else 1.2)) | (deep > self.far + 14) | (deep < 1)
        else:
            gone = (s < -1.2) & (deep < self.gone)
        if flat:
            if kind(o) not in ("water", "sea"):
                co[:, 2] += np.where(gone, 0, self.lift(x, z, np.where(gone, 99, s), was_old, co[:, 2])) - (.05 * s * (np.abs(s) < 1.3) if was_old else 0)
                self.mix(mesh, x, z, s, was_old)
        else:
            piece = islands(mesh)
            many = np.bincount(piece)
            px, pz = np.bincount(piece, x) / many, np.bincount(piece, z) / many
            ps, pd = self.side(px, pz), (px - self.eye.x) * self.ahead.x + (pz - self.eye.y) * self.ahead.y
            out = ((ps > self.beyond) | (pd > self.far + 5) | (pd < self.front)) if was_old else ((ps < 0) & (pd < self.gone))
            up = np.zeros(len(many))
            stands = None if was_old or self.level is None else np.nan_to_num(self.height(0, px[~out], pz[~out]), nan=1e3)
            if stands is not None and self.posts:           # a landing's planks stand on posts: the shore that comes up leaves them where they are
                foot = np.full(len(many), 1e9)
                np.minimum.at(foot, piece, co[:, 2])
                stands[foot[~out] > stands + 1.2] = 1e3
            up[~out] = self.lift(px[~out], pz[~out], ps[~out], was_old, stands)
            co[:, 2] += up[piece]
            gone = out[piece]
        write(mesh, co)
        drop(mesh, gone)

    def mix(self, mesh, x, z, s, was_old):
        """Patches of the other ground's colour, half and half at the seam."""
        _, tree, colours = self.heights[0 if was_old else 1]
        t = np.abs(s) / WIDE
        share = .5 * (1 - smooth(t * 1.05 + .55 * noise(x + 40, z, 2.2) * np.minimum(1, t * 6)))
        at = np.nonzero((np.abs(s) < WIDE) & (share > .01))[0]
        if not len(at) or not colours:
            return
        other = np.zeros((len(x), 4))
        for i in at:
            other[i] = colours[tree.find((-x[i], -z[i], 0))[1]]
        full = np.zeros(len(x))
        full[at] = share[at]
        paint = mesh.color_attributes["Shade"]
        c = np.empty(len(paint.data) * 4, np.float32)
        paint.data.foreach_get("color", c)
        c = c.reshape(-1, 4)
        if paint.domain != "POINT":
            loops = np.empty(len(mesh.loops), np.int32)
            mesh.loops.foreach_get("vertex_index", loops)
            full, other = full[loops], other[loops]
        c += (other - c) * full[:, None]
        paint.data.foreach_set("color", c.astype(np.float32).ravel())

    def clear(self, some, scene, cam, left=2., right=-1.):
        """Takes away what stands between the camera and the road, and between `left` and `right` in the picture all that is taller than the road lies."""
        bpy.context.view_layer.update()
        spots = [(world_to_camera_view(scene, cam, V((-p[0], -p[1], p[2])))) for p in self.points]
        sx, sy, sd = (np.array([getattr(p, k) for p in spots]) for k in "xyz")
        order = np.argsort(sx)
        for o in some:
            if is_ground(o) or not len(o.data.vertices):
                continue
            mesh = o.data
            co = read(mesh)
            view = np.array(cam.matrix_world.inverted())
            c = co @ view[:3, :3].T + view[:3, 3]
            up = 1 / np.tan(cam.data.angle / 2)
            d = np.maximum(-c[:, 2], .1)
            u, v = c[:, 0] / d * up / (16 / 9) / 2 + .5, c[:, 1] / d * up / 2 + .5
            line, away = np.interp(u, sx[order], sy[order]), np.interp(u, sx[order], sd[order])
            on = (u > sx.min() - .03) & (u < sx.max() + .05) & (v > line - .004) & (v < line + .1) & (d < away - 1.6)
            if on.any() or left < right:
                # A tree that is an object of its own goes or stays as a whole.
                whole = np.ptp(co[:, :2], 0).max() < 20
                piece = np.zeros(len(co), int) if whole else islands(mesh)
                many = np.bincount(piece)
                hit = np.bincount(piece, on) > 0
                if left < right:
                    pu, pd, top = np.bincount(piece, u) / many, np.bincount(piece, d) / many, np.full(len(many), -9.)
                    np.maximum.at(top, piece, v)
                    hit |= (pu > left) & (pu < right) & (pd < np.interp(pu, sx[order], sd[order])) & (top > np.interp(pu, sx[order], sy[order]) + .01)
                    hit |= whole & (pu > .6) & (pu < 1.4) & (np.ptp(co[:, 2]) > 4)   # no crown without its trunk in the new land's half
                drop(mesh, hit[piece])
