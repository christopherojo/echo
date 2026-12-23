"""Shared arithmetic for lands sculpted as one piece (docs/DECISIONS.md D51): noise, distances, trails, and a survey to look things up in.

Coordinates are Unity's own (x east, y up, z north, metres). "Inside" is always a distance in metres: positive on the walkable
ground, zero at its edge, negative beyond it. SaltcoastLand still has its own older copy of these.
"""
import math
import numpy as np

def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)

def value(x, z, seed):
    xi, zi = np.floor(x), np.floor(z)
    fx, fz = x - xi, z - zi
    fx, fz = fx * fx * (3 - 2 * fx), fz * fz * (3 - 2 * fz)
    def at(i, k):
        n = np.sin((xi + i) * 127.1 + (zi + k) * 311.7 + seed * 74.7) * 43758.5453
        return n - np.floor(n)
    return (at(0, 0) * (1 - fx) + at(1, 0) * fx) * (1 - fz) + (at(0, 1) * (1 - fx) + at(1, 1) * fx) * fz

def rough(x, z, size, seed, octaves=3):
    """-1 to 1, the same for the same place; the largest lumps are this big (m)."""
    total, weight, out = 0, 1, np.zeros_like(np.asarray(x, float))
    for i in range(octaves):
        k = 2 ** i / size
        out += weight * (value(x * k, z * k, seed + i * 13) * 2 - 1)
        total, weight = total + weight, weight * .5
    return out / total

def ridged(x, z, size, seed, octaves=4):
    """0 to 1, with sharp crests: mountains."""
    total, weight, out = 0, 1, np.zeros_like(np.asarray(x, float))
    for i in range(octaves):
        k = 2 ** i / size
        out += weight * (1 - np.abs(value(x * k + i * 3.7, z * k - i * 5.1, seed + i * 17) * 2 - 1)) ** 2
        total, weight = total + weight, weight * .45
    return out / total

def in_rect(x, z, r):
    dx, dz = np.abs(x - (r[0] + r[1]) / 2) - (r[1] - r[0]) / 2, np.abs(z - (r[2] + r[3]) / 2) - (r[3] - r[2]) / 2
    return -np.where((dx > 0) & (dz > 0), np.hypot(np.maximum(dx, 0), np.maximum(dz, 0)), np.maximum(dx, dz))

def curve(nodes, step=.7):
    """A smooth line through nodes of (x, z, height, half width), cut into short pieces."""
    p = np.array([nodes[0]] + list(nodes) + [nodes[-1]], float)
    out = []
    for a, b, c, d in zip(p, p[1:], p[2:], p[3:]):
        n = max(2, int(np.hypot(*(c - b)[:2]) / step))
        for t in np.arange(n) / n:
            out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return np.array(out + [p[-1]])

def trail(x, z, lines):
    """How far inside the trails a place is, and the height of the nearest."""
    x, z = np.asarray(x, float), np.asarray(z, float)
    inside, height, weight = np.full_like(x, -1e9), np.zeros_like(x), np.zeros_like(x)
    for line in lines:
        for (x0, z0, y0, w0), (x1, z1, y1, w1) in zip(line[:-1], line[1:]):
            t = np.clip(((x - x0) * (x1 - x0) + (z - z0) * (z1 - z0)) / ((x1 - x0) ** 2 + (z1 - z0) ** 2 + 1e-9), 0, 1)
            d = w0 + (w1 - w0) * t - np.hypot(x - x0 - t * (x1 - x0), z - z0 - t * (z1 - z0))
            w = np.exp(np.clip(2.2 * d, -300, 50))
            inside, height, weight = np.maximum(inside, d), height + w * (y0 + (y1 - y0) * t), weight + w
    return inside, height / np.maximum(weight, 1e-280)

def relief(x, z, spots, reach):
    """Heights drawn like a map maker's: a smooth surface past the nearest of these spot heights (x, z, height)."""
    total, weight = np.zeros_like(x), np.zeros_like(x)
    nearest = np.full_like(x, 1e9)
    for sx, sz, _ in spots:
        nearest = np.minimum(nearest, np.hypot(x - sx, z - sz))
    for sx, sz, h in spots:
        w = np.exp(-(np.hypot(x - sx, z - sz) - nearest) / reach)
        total, weight = total + w * h, weight + w
    return total / weight

def spread(*parts):
    """Grid lines from (low, high, step) stretches that follow each other."""
    out = []
    for low, high, step in parts:
        out += list(np.arange(low, high - 1e-6, step))
    return np.array(out + [parts[-1][1]])

def contour(field, x, z):
    """Where a field on a grid is zero, as short pieces."""
    pieces = []
    for k, i in zip(*np.nonzero((np.minimum(np.minimum(field[:-1, :-1], field[1:, :-1]), np.minimum(field[:-1, 1:], field[1:, 1:])) <= 0)
                                & (np.maximum(np.maximum(field[:-1, :-1], field[1:, :-1]), np.maximum(field[:-1, 1:], field[1:, 1:])) > 0))):
        ring = [(i, k), (i + 1, k), (i + 1, k + 1), (i, k + 1)]
        v, cuts = [field[q[1], q[0]] for q in ring], []
        for a in range(4):
            b = (a + 1) % 4
            if (v[a] > 0) != (v[b] > 0):
                t = v[a] / (v[a] - v[b])
                cuts.append((x[ring[a][0]] + (x[ring[b][0]] - x[ring[a][0]]) * t, z[ring[a][1]] + (z[ring[b][1]] - z[ring[a][1]]) * t))
        pieces += [cuts[j:j + 2] for j in range(0, len(cuts) - 1, 2)]
    return pieces

class Survey:
    """A field measured once on a fine grid, to look places up in."""
    def __init__(self, x0, x1, z0, z1, step=.25):
        self.x0, self.z0, self.step = x0, z0, step
        self.x, self.z = np.meshgrid(np.arange(x0, x1, step), np.arange(z0, z1, step))
    def at(self, field, x, z):
        i, k = min(max((x - self.x0) / self.step, 0), field.shape[1] - 1.001), min(max((z - self.z0) / self.step, 0), field.shape[0] - 1.001)
        a, b = int(i), int(k)
        u, v = i - a, k - b
        return float((field[b, a] * (1 - u) + field[b, a + 1] * u) * (1 - v) + (field[b + 1, a] * (1 - u) + field[b + 1, a + 1] * u) * v)
