"""A map of the plan, and the widths of its gaps, for Blender's own Python:  <Blender>/4.2/python/bin/python map.py <picture folder>"""
import sys
from pathlib import Path
ROOT = Path(__file__).resolve().parent
sys.path[:0] = [str(ROOT), str(ROOT.parent)]
import numpy as np
import land

def edge_gap(a, b, step=.02):
    """Along a straight line from a to b (x, z): where the floor ends, where the next begins, how wide that is, and both heights."""
    a, b = np.array(a, float), np.array(b, float)
    n = int(np.hypot(*(b - a)) / step)
    p = a + (b - a) * np.linspace(0, 1, n)[:, None]
    g, gy = land.walk(p[:, 0], p[:, 1])
    f, fy, _, _ = land.in_air(p[:, 0], p[:, 1])
    on, y = np.maximum(g, f) > 0, np.where(f > g, fy, gy)
    out = np.nonzero(~on)[0]
    if not len(out):
        return None
    first, last = out[0], out[-1]
    return p[max(0, first - 1)], p[min(n - 1, last + 1)], float(np.hypot(*(p[min(n - 1, last + 1)] - p[max(0, first - 1)]))), float(y[max(0, first - 1)]), float(y[min(n - 1, last + 1)])

if __name__ == "__main__":
    for name, a, b in (("lesson gap", (-13, 2), (-5, 2)), ("seal 1", (-12.4, 3), (-12.4, 13)), ("course A push", (11, 34.5), (2, 34.4)), ("A to stone", (10.6, 36.4), (7, 38.4)), ("stone to R1", (7, 38.4), (3, 36)),
                       ("R1 R2", (-10.8, 33.2), (-15.6, 34.7)), ("R3 R4", (-45.8, 34.1), (-50.6, 35)), ("fork push 1", (-62.4, 37), (-62.4, 46.5)), ("fork push 2", (-62.4, 46.5), (-62.4, 56)), ("fork R5", (-64, 36.3), (-68.6, 37.4)),
                       ("R5 tower", (-75.4, 41.8), (-76, 46)), ("tower R6", (-76, 46), (-75.8, 50)), ("R6 ledge", (-73, 54.4), (-66, 55.8)), ("seal 5", (-73.6, 54), (-74.2, 60.2)), ("seal 4", (-76, 46), (-82.2, 47.4)),
                       ("course B push", (-52, 57.1), (-44, 57)), ("ledge root", (-53.4, 57), (-53, 59.4)), ("root R7", (-44, 60), (-43, 57)), ("R8 R9", (-10, 52.4), (-5.6, 52.6)), ("R9 head", (4, 52.8), (9, 52.3))):
        g = edge_gap(a, b)
        print(f"{name:15}", "no gap" if g is None else "%.2f m  up %+.2f   from (%.1f, %.1f) to (%.1f, %.1f)" % (g[2], g[4] - g[3], *g[0], *g[1]))
    import struct, zlib
    step = .25
    x, z = np.meshgrid(np.arange(-96, 66, step), np.arange(80, -26, -step))
    h = land.height(x.ravel(), z.ravel()).reshape(x.shape)
    g, gy = land.walk(x, z)
    f, fy, _, _ = land.in_air(x, z)
    t = np.clip((h + 16) / 46, 0, 1)[..., None]
    c = np.array([40, 30, 70]) * (1 - t) + np.array([190, 180, 190]) * t
    gz, gx = np.gradient(h, step)
    c = c * (np.clip(.9 + gx * .18 + gz * .1, .45, 1.25)[..., None])
    way = lambda y: np.stack([90 + 7 * y, 200 - 3 * y, 90 + 0 * y], -1)
    c = np.where((g > 0)[..., None], way(gy), c)
    c = np.where((f > 0)[..., None], np.stack([255 + 0 * fy, 220 - 8 * fy, 60 + 0 * fy], -1), c)
    for name, (a, b, _, _) in land.MOVING.items():
        for q in (a, b):
            c = np.where(((np.abs(x - q[0]) < 1.8) & (np.abs(z - q[2]) < 1.7))[..., None], [80, 160, 255], c)
    for k in range(-95, 66, 5):
        c = np.where((np.abs(x - k) < step * .5)[..., None], c * (.55 if k % 10 == 0 else .8), c)
    for k in range(-25, 80, 5):
        c = np.where((np.abs(z - k) < step * .5)[..., None], c * (.55 if k % 10 == 0 else .8), c)
    for spot in land.SPOTS:
        c = np.where(((np.abs(x - spot[0]) < .25) & (np.abs(z - spot[1]) < .25))[..., None], [255, 0, 0], c)
    c = np.clip(c, 0, 255).astype(np.uint8)
    rows = b"".join(b"\0" + r.tobytes() for r in c)
    chunk = lambda k, d: struct.pack(">I", len(d)) + k + d + struct.pack(">I", zlib.crc32(k + d))
    (Path(sys.argv[1]) / "map.png").write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", c.shape[1], c.shape[0], 8, 2, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(rows, 6)) + chunk(b"IEND", b""))
