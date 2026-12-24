"""Draws the land from above and measures it, before anything is modelled:  blender -b -P map.py -- <picture.png>

Sand is a way on land, rose a bridge, pale blue a floor of still water, gold the isle where it lies in the end, violet the two pans.
"""
import struct, sys, zlib
from pathlib import Path
sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parent
sys.path[:0] = [str(ROOT), str(ROOT.parent)]
import numpy as np
from land import *

s = .3
xs, zs = np.arange(-116, 116, s), np.arange(272, -50, -s)
x, z = np.meshgrid(xs, zs)
flat = lambda f: f(x.ravel(), z.ravel())
h = flat(height).reshape(x.shape)
layers = {}
for name, f in (("land", on_land), ("bridges", on_deck), ("isle", on_isle)):
    a, b = flat(f)
    layers[name] = a.reshape(x.shape), b.reshape(x.shape)
layers["pans"] = flat(on_pans).reshape(x.shape), np.full(x.shape, SCALES)
layers["water"] = flat(on_glass).reshape(x.shape), np.zeros(x.shape)

shown = np.maximum(h, -1.4)
gz, gx = np.gradient(shown, -s, s)
light = np.clip((.45 * -gx + .35 * -gz + 1) / np.sqrt(gx ** 2 + gz ** 2 + 1), 0, 1.2)
tint = np.stack([np.interp(h, [0, 4, 10, 18, 30, 50], c) for c in ([112, 128, 146, 166, 190, 214], [98, 112, 126, 146, 172, 200], [136, 150, 164, 184, 206, 226])], -1)
lake = h < 0
tint[lake], light[lake] = (112, 96, 170), 1.
tint = np.where(((np.abs(h % 5) < .15) & ~lake)[..., None], tint * .84, tint)
COLOURS = dict(land=(226, 204, 176), bridges=(222, 158, 176), water=(178, 216, 240), isle=(238, 200, 112), pans=(186, 140, 232))
total = 0
for name in ("water", "bridges", "pans", "isle", "land"):
    inside, y = layers[name]
    on = inside > 0
    tint[on] = np.array(COLOURS[name]) * (.8 + .01 * np.clip(y[on], 0, 21))[:, None]
    light[on] = 1.
    tint[np.abs(inside) < .22] = np.array(COLOURS[name]) * .5
    vz, vx = np.gradient(y, -s, s)
    # The rim of every layer blends to the next one's height; what counts is the ground under a player's feet.
    steep = np.where((inside > .7) & (steps_at(x, z) == 0), np.hypot(vx, vz), 0)
    k = np.unravel_index(steep.argmax(), steep.shape)
    total += on.sum() * s * s
    print("[land] %-8s %5.0f m2, steepest %.2f at (%.0f, %.0f)" % (name, on.sum() * s * s, steep.max(), xs[k[1]], zs[k[0]]))
print("[land] all ways %.0f m2" % total)

def way(names):
    """Length and slopes of a way that runs through several pieces, from its first to its last point."""
    pts = np.concatenate([curve(n) for n in names])
    d = np.hypot(*np.diff(pts[:, :2], axis=0).T)
    rise = np.abs(np.diff(pts[:, 2]))
    slope = [(rise[max(0, i - 3):i + 4].sum() / max(d[max(0, i - 3):i + 4].sum(), 1e-6)) for i in range(len(d))]
    return d.sum(), max(slope), pts[:, 3].min() * 2, pts[0, 2], pts[-1, 2]
ALONG = [("start to the scales", [ENTRY, DOWN, [(-47, 31, SCALES, 4), (-42, 40, SCALES, 3)]]), ("scales to the bollard", [QUAYS[1], [(-37.4, 55, SCALES, 5)] * 2, KING_WEST, KING_EAST, [(36.4, 58, SPUR, 4)] * 2, TO_ROUND]),
         ("garden way", [STAIR, BRANCH]), ("bollard to the hand", [TO_PALM]), ("the night walk", [[(0, 118, 0, 5)] * 2, NIGHT, STEP_UP]), ("hall to the choice", [[(0, 198, HALL, 5)] * 2, STEP_ON])]
direct = 0
for name, pieces in ALONG:
    size, slope, wide, a, b = way(pieces)
    direct += size if name != "garden way" else 0
    print("[land] %-22s %4.0f m, steepest %.2f, narrowest %.1f m, %.1f to %.1f m high" % (name, size, slope, wide, a, b))
print("[land] direct way %.0f m, %.0f s at 7 m/s; once round the bollard %.0f m" % (direct, direct / 7, 2 * np.pi * ROUND["r"]))
# How much room there is to fight: the area of each room, and the largest circle that fits into it.
every, _ = flat(walk)
every = every.reshape(x.shape)
for name, ring in [(n, q) for n, (q, _) in ROOMS.items()] + [("drowned court", COURT)]:
    own = poly(x, z, ring)
    k = np.unravel_index(np.where(own > 0, np.minimum(own, every), -1).argmax(), own.shape)
    print("[land] %-14s %4.0f m2, a circle of %.1f m fits in at (%.1f, %.1f)" % (name, ((own > 0) & (every > 0)).sum() * s * s, min(own[k], every[k]), xs[k[1]], zs[k[0]]))

FONT = {"0": ("111", "101", "101", "101", "111"), "1": ("010", "110", "010", "010", "111"), "2": ("111", "001", "111", "100", "111"), "3": ("111", "001", "111", "001", "111"), "4": ("101", "101", "111", "001", "001"),
        "5": ("111", "100", "111", "001", "111"), "6": ("111", "100", "111", "101", "111"), "7": ("111", "001", "001", "010", "010"), "8": ("111", "101", "111", "101", "111"), "9": ("111", "101", "111", "001", "111")}
rgb = np.clip(tint * light[..., None], 0, 255)
def number(n, px, pz, size=5):
    text = str(n)
    i, k = int((px - xs[0]) / s) - len(text) * 2 * size, int((zs[0] - pz) / s) - 3 * size
    pad = 5
    rgb[k - pad:k + 5 * size + pad, i - pad:i + (4 * len(text) - 1) * size + pad] = (52, 38, 70)
    for j, c in enumerate(text):
        for r_, row in enumerate(FONT[c]):
            for q, bit in enumerate(row):
                if bit == "1":
                    a, b = k + r_ * size, i + (j * 4 + q) * size
                    rgb[a:a + size, b:b + size] = (255, 236, 200)
for n, (px, pz) in enumerate(((4, -28), (0, 9), (-47, 29), (-48.4, 55), (0, 53), (4, 87), (52, 80), (0, 118), (-20.6, 149), (0, 198), (0, 224)), 1):
    number(n, px, pz)
# Twenty metres, for scale.
rgb[-24:-18, 24:24 + int(20 / s)] = (255, 236, 200)
rgb = rgb.astype(np.uint8)
raw = b"".join(b"\0" + row.tobytes() for row in rgb)
def chunk(kind, data):
    return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))
if "--" in sys.argv:
    out = sys.argv[sys.argv.index("--") + 1]
    Path(out).write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", rgb.shape[1], rgb.shape[0], 8, 2, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(raw)) + chunk(b"IEND", b""))
