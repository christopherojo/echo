"""Draws the land from above, for a look before anything is modelled:  blender -b -P map.py -- <picture.png>"""
import struct, sys, zlib
from pathlib import Path
sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parent
sys.path[:0] = [str(ROOT), str(ROOT.parent)]
from land import *

s = .4
x, z = np.meshgrid(np.arange(-60, 110, s), np.arange(500, 60, -s))
h, (inside, path) = height(x.ravel(), z.ravel()).reshape(x.shape), walk(x, z)
gz, gx = np.gradient(h, -s, s)
light = np.clip((.45 * gx * -1 + .35 * -gz + 1) / np.sqrt(gx ** 2 + gz ** 2 + 1), 0, 1.2)
tint = np.stack([np.interp(h, [-4, 0, 6, 14, 24, 45], c) for c in ([190, 150, 150, 176, 200, 220], [180, 172, 178, 190, 205, 225], [140, 90, 96, 120, 160, 220])], -1)
tint = np.where((h < SEA)[..., None], np.array([70, 160, 190]) + 8 * (h - SEA)[..., None], tint)
tint = np.where((inside > 0)[..., None], np.array([226, 200, 160]) * (.8 + .02 * np.clip(path, 0, 12))[..., None], tint)
tint = np.where(((np.abs(h % 2) < .08) & (inside < 0) & (h > SEA))[..., None], tint * .85, tint)
steep = np.hypot(gx, gz)
ok = inside > .6
for r in BUILT:
    ok &= in_rect(x, z, r) < -.8
print("steepest way %.2f" % np.where(ok, steep, 0).max(), "at", [(round(float(x[k, i])), round(float(z[k, i]))) for k, i in [np.unravel_index(np.argmax(np.where(ok, steep, 0)), x.shape)]], "way area %d m2" % ((inside > 0).sum() * s * s), "heights %.1f to %.1f" % (h.min(), h.max()))
for line, name in zip(LINES, ("the walk", "the climb", "the headland", "onward")):
    d = np.hypot(*np.diff(line[:, :2], axis=0).T)
    slope = np.abs(np.diff(line[:, 2])) / np.maximum(d, 1e-6)
    print("%-13s %4.0f m, %4.1f s at a run, steepest %.2f" % (name, d.sum(), d.sum() / 7, slope[d > .05].max()))
for name, r in dict(FIELD=FIELD, GREEN=GREEN, SILENT=SILENT, OVERLOOK=OVERLOOK, YARD=YARD, COURT=SEA_COURT).items():
    print("%-9s %4.1f x %4.1f m" % (name, r[1] - r[0], r[3] - r[2]))
rgb = np.clip(tint * light[..., None], 0, 255).astype(np.uint8)
half = rgb.shape[0] // 2                                                # the south beside the north
rgb = np.concatenate([rgb[half:half * 2], np.zeros((half, 6, 3), np.uint8), rgb[:half]], 1)
raw = b"".join(b"\0" + row.tobytes() for row in rgb)
def chunk(kind, data):
    return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))
out = sys.argv[sys.argv.index("--") + 1]
Path(out).write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", rgb.shape[1], rgb.shape[0], 8, 2, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(raw)) + chunk(b"IEND", b""))
