"""Draws the land from above, for a look before anything is modelled:  blender -b -P map.py -- <picture.png>"""
import struct, sys, zlib
from pathlib import Path
sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parent
sys.path[:0] = [str(ROOT), str(ROOT.parent)]
import numpy as np
from land import *

s = .3
x, z = np.meshgrid(np.arange(-62, 72, s), np.arange(272, -44, -s))
h, (inside, path) = height(x.ravel(), z.ravel()).reshape(x.shape), on_land(x, z)
gz, gx = np.gradient(h, -s, s)
light = np.clip((.45 * -gx + .35 * -gz + 1) / np.sqrt(gx ** 2 + gz ** 2 + 1), 0, 1.2)
tint = np.stack([np.interp(h, [-16, -4, 1, 8, 20, 40], c) for c in ([70, 96, 128, 152, 176, 210], [66, 88, 150, 168, 176, 205], [104, 112, 86, 98, 130, 200])], -1)
tint = np.where((inside > 0)[..., None], np.array([224, 200, 168]) * (.85 + .03 * np.clip(path, -5, 6))[..., None], tint)
for line, _ in WATERS:
    w, level = trail(x, z, [line])
    tint = np.where(((w > 0) & (h < level))[..., None], np.array([96, 170, 196]), tint)
tint = np.where(((np.abs(h % 5) < .1) & (inside < 0))[..., None], tint * .82, tint)
steep = np.hypot(gx, gz)
on = inside > .5
k, i = np.unravel_index(np.argmax(np.where(on, steep, 0)), x.shape)
print("steepest way %.2f at (%.0f, %.0f)" % (steep[k, i], x[k, i], z[k, i]), "way area %d m2" % (on.sum() * s * s), "heights %.1f to %.1f" % (h.min(), h.max()))
for (name, nodes), line in zip(WAYS.items(), LINES):
    d = np.hypot(*np.diff(line[:, :2], axis=0).T)
    slope = np.abs(np.diff(line[:, 2])) / np.maximum(d, 1e-6)
    print("%-11s %4.0f m, steepest %.2f, half width %.2f to %.2f" % (name, d.sum(), slope[d > .05].max(), line[:, 3].min(), line[:, 3].max()))
for zz in range(-10, 260, 4):                                           # how wide the way is, row by row
    r = np.argmin(np.abs(z[:, 0] - zz)); xs = x[0][inside[r] > 0]
    print(zz, "%.0f..%.0f (%.0f m)" % (xs.min(), xs.max(), len(xs) * s) if len(xs) else "-", end=" | ")
print()
rgb = np.clip(tint * light[..., None], 0, 255).astype(np.uint8)
raw = b"".join(b"\0" + row.tobytes() for row in rgb)
def chunk(kind, data):
    return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))
Path(sys.argv[sys.argv.index("--") + 1]).write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", rgb.shape[1], rgb.shape[0], 8, 2, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(raw)) + chunk(b"IEND", b""))
