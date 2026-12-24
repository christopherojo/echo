"""Draws the land from above, for a look before anything is modelled:  blender -b -P map.py -- <picture.png>"""
import struct, sys, zlib
from pathlib import Path
sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parent
sys.path[:0] = [str(ROOT), str(ROOT.parent)]
import numpy as np
from land import *

s = .4
x, z = np.meshgrid(np.arange(-100, 104, s), np.arange(258, -48, -s))
h, (inside, path) = height(x.ravel(), z.ravel()).reshape(x.shape), on_land(x, z)
gz, gx = np.gradient(h, -s, s)
light = np.clip((.45 * -gx + .35 * -gz + 1) / np.sqrt(gx ** 2 + gz ** 2 + 1), 0, 1.2)
tint = np.stack([np.interp(h, [-12, -2, 4, 14, 24, 45], c) for c in ([70, 96, 118, 142, 176, 210], [66, 88, 142, 168, 176, 205], [104, 112, 96, 98, 150, 220])], -1)
tint = np.where((inside > 0)[..., None], np.array([214, 190, 168]) * (.75 + .012 * np.clip(path, -5, 22))[..., None], tint)
for line, _ in WATERS:
    w, level = trail(x, z, [line])
    tint = np.where(((w > 0) & (h < level))[..., None], np.array([96, 170, 196]), tint)
tint = np.where((on_arches(x, z) > 0)[..., None], np.array([190, 140, 230]), tint)
for p in PIERS:
    tint = np.where((np.maximum(np.abs(x) - 2.4, np.abs(z - p) - 1) < 0)[..., None], np.array([90, 50, 140]), tint)
tint = np.where(((np.abs(h % 5) < .12) & (inside < 0))[..., None], tint * .82, tint)
steep = np.hypot(gx, gz)
tint = np.where((on_boards(x, z) > 0)[..., None], np.array([140, 90, 60]), tint)
print("steepest way %.2f" % np.where(inside > .5, steep, 0).max(), "at", [(round(float(x[k, i])), round(float(z[k, i]))) for k, i in [np.unravel_index(np.argmax(np.where(inside > .5, steep, 0)), x.shape)]], "way area %d m2" % ((inside > 0).sum() * s * s), "heights %.1f to %.1f" % (h.min(), h.max()))
for line, name in zip(LINES, ("entry", "to the mill", "under the arches", "to the washing", "back", "hill", "onward")):
    d = np.hypot(*np.diff(line[:, :2], axis=0).T)
    slope = np.abs(np.diff(line[:, 2])) / np.maximum(d, 1e-6)
    print("%-17s %4.0f m, steepest %.2f" % (name, d.sum(), slope[d > .05].max()))
rgb = np.clip(tint * light[..., None], 0, 255).astype(np.uint8)
raw = b"".join(b"\0" + row.tobytes() for row in rgb)
def chunk(kind, data):
    return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))
out = sys.argv[sys.argv.index("--") + 1]
Path(out).write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", rgb.shape[1], rgb.shape[0], 8, 2, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(raw)) + chunk(b"IEND", b""))
