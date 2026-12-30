"""Walks over the training ground's land as numbers: is everything as high, flat and wide as promised, and does a way lead back from
everywhere?   blender -b --factory-startup --python-exit-code 1 -P check.py [-- <folder for a map>]"""
import sys
from pathlib import Path
sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parent
sys.path[:0] = [str(ROOT), str(ROOT.parent)]
import numpy as np
from land import *

STEP = .25
xs, zs = np.arange(-46, 54, STEP), np.arange(-54, 56, STEP)
X, Z = np.meshgrid(xs, zs)
H, INSIDE, Y, RIM_D = height(X, Z, True)
at = lambda x, z: float(height(np.array([x]), np.array([z]))[0])
bad = []
def want(ok, words):
    print("[check]", "ok  " if ok else "BAD ", words)
    if not ok:
        bad.append(words)

for name, (c, r, y) in PADS.items():
    on = np.hypot(X - c[0], Z - c[1]) <= r
    want(np.abs(H[on] - y).max() < .005, f"{name}: {y} m, off by {np.abs(H[on] - y).max():.4f}")
for name, r in (("start", START), ("lane", LANE), ("landing", (34, 40, 19.7, 24.4, 2.))):
    on = in_rect(X, Z, r[:4]) >= 0
    want(np.abs(H[on] - r[4]).max() < .005, f"{name}: {r[4]} m, off by {np.abs(H[on] - r[4]).max():.4f}")
on = np.hypot(X - 37, Z) <= 5
want(np.abs(H[on] - 1).max() < .031, f"sweeps: off by {np.abs(H[on] - 1).max():.4f}")
on = np.hypot(X - HILL[0], Z - HILL[1]) <= 4.99
want(np.abs(H[on] - HILL_Y).max() < .03, f"hill top: off by {np.abs(H[on] - HILL_Y).max():.4f}")

gz, gx = np.gradient(H, STEP)
steep = np.degrees(np.arctan(np.hypot(gx, gz)))
for a, b in WAYS:
    p, q = way_ends(a, b)
    d, _ = slope(X, Z, p, q, WIDE - .3)
    on = d > 0
    want(steep[on].max() < 20.5, f"way {a} to {b}: {steep[on].max():.1f} degrees")
for k, (a, b, half) in enumerate(RAMPS):
    d, _ = slope(X, Z, a, b, half - .3)
    want(steep[d > 0].max() < 22.5, f"ramp {k}: {steep[d > 0].max():.1f} degrees")
for q in (-2.8, -1.5, 0, 1.5, 2.8):
    line = np.arange(-1.2, 14, .02)
    px, pz = zip(*(bow_at(s, q) for s in line))
    h = height(np.array(px), np.array(pz))
    where = [line[np.argmax(h > 2 + RISE * (k + .5))] for k in range(4)]
    foot = [line[np.argmax(h > 2 + RISE * k + .06)] for k in range(4)]
    top = [line[np.argmax(h > 2 + RISE * (k + 1) - .06)] for k in range(4)]
    deep = [foot[k + 1] - top[k] for k in range(3)]
    levels = [float(np.median(h[(line > where[k] + .7) & (line < (where[k + 1] - .7 if k < 3 else 11.6))])) for k in range(4)]
    want(min(deep) > 2.39 and all(abs(l - 2 - RISE * (k + 1)) < .03 for k, l in enumerate(levels)), f"crag at {q:+.1f}: ledges {[round(l, 2) for l in levels]}, {[round(d, 2) for d in deep]} m deep")
line = np.linspace(0, 1, 400)
h = height(28 + (12 - 28) * line, 37 + 4 * line)
want(h[32:-32].max() < 3 and np.count_nonzero(h < 5) / 400 * 16.49 > 14.8 and abs(at(28.2, 36.95) - TOP) < .03 and abs(at(11.8, 41.05) - HILL_EDGE) < .03, f"gap: {np.count_nonzero(h < 5) / 400 * 16.49:.1f} m wide, floor {h[8:-8].min():.2f} to {np.median(h):.2f}")
for x in (33.7, 35, 37, 39, 40.3):
    h = height(np.full(241, x), np.linspace(6, 18, 241))
    want(h[4:-4].max() < WATER and abs(at(x, 5.98) - BANK) < .05 and abs(at(x, 18.02) - BANK) < .08, f"pond at x {x}: deepest {WATER - h.min():.2f} m, banks {at(x, 5.98):.2f} and {at(x, 18.02):.2f}")

# ---- who gets where: 0.5 m steps; up a slope of 45 degrees or a jump of 1.5 m, down from anywhere ----------------------------------
n = 2
H2 = np.where(RIM_D > .1, H, np.nan)
STANDS = steep < 48                                                    # one can't jump off a ledge's front, only slide down
def climbs(jump):
    """From every square: the neighbours one gets up to."""
    out = []
    for di, dk in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)):
        for far_ in (1, 2, 3, 4, 6):
            other = np.roll(np.roll(H2, -dk * far_, 0), -di * far_, 1)
            out.append((dk * far_, di * far_, other))
    return out
def back(jump):
    """The squares from which one gets to the hub."""
    ok = (np.hypot(X, Z) < 1) & np.isfinite(H2)
    moves = climbs(jump)
    while True:
        before = ok.sum()
        for dk, di, other in moves:
            to = np.roll(np.roll(ok, -dk, 0), -di, 1)
            ok |= to & np.isfinite(H2) & (other - H2 < np.where(STANDS, jump, .04))
        if ok.sum() == before:
            return ok
for jump, words in ((1.35, "jumping up 1.35 m"),):
    ok = back(jump)
    lost = np.isfinite(H2) & ~ok
    want(not lost.any(), f"back to the hub {words}: {lost.sum()} squares can't" + (f", such as {[(float(X[p]), float(Z[p]), round(float(H[p]), 2)) for p in list(zip(*np.nonzero(lost)))[::max(1, lost.sum() // 6)][:7]]}" if lost.any() else ""))
def forth(jump, start, barred=None):
    """The squares one gets to from a place."""
    ok = (np.hypot(X - start[0], Z - start[1]) < .5) & np.isfinite(H2)
    if barred is not None:
        ok &= ~barred
    while True:
        before = ok.sum()
        for di, dk in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)):
            for far_ in (1, 2, 3, 4, 6, 8, 11, 14):
                fr, h0 = np.roll(np.roll(ok & STANDS, dk * far_, 0), di * far_, 1), np.roll(np.roll(H2, dk * far_, 0), di * far_, 1)
                new = fr & np.isfinite(H2) & (H2 - h0 < jump)
                ok |= new & (~barred if barred is not None else True)
        if ok.sum() == before:
            return ok
crag = (H > 6.6) & (X > 26) & (Z > 30)
top = (H > 7.3) & (X < 13) & (X > -3) & (Z > 35)
ok = forth(1.6, (0, 0), crag)
want(not (ok & top).any(), "nobody gets onto the hill top but over the ravine")
ok = forth(1.6, (0, 0), (np.hypot(X - 37, Z - 21) < 0) | (on_bow(X, Z)[0] > -1) & (on_bow(X, Z)[0] < 2.6) & (np.abs(on_bow(X, Z)[1]) < 5) & (H > 3))
want(not (ok & crag).any(), "nobody gets onto the crag but over its ledges")
want(H2[np.isfinite(H2)].size > 0 and ring_distance(np.array([p[0] for p, _, _ in PADS.values()]), np.array([p[1] for p, _, _ in PADS.values()]), RIM).min() > 9, "all pads inside the rim")
for name, (c, r, y) in PADS.items():
    print("[check] rim beside", name, round(float(ring_distance(np.array([c[0]]), np.array([c[1]]), RIM)[0]) - r, 2), "m off its edge")

# The campaign's camera stands 18 m south of a player and 10 m above: does the land itself hide anybody's chest?
hidden = np.zeros(H.shape, bool)
for k in range(1, int(18 / STEP)):
    hidden[k:] |= H[:-k] > H[k:] + 1 + .554 * k * STEP
hidden &= RIM_D > .5
want(hidden.sum() * STEP ** 2 < 45, f"the land hides {hidden.sum() * STEP ** 2:.0f} square metres from the camera, on firm ground {(hidden & (INSIDE > 0)).sum() * STEP ** 2:.1f}")
spots = {}
for p in zip(*np.nonzero(hidden)):
    key = (int(X[p] // 4 * 4), int(Z[p] // 4 * 4)); spots[key] = spots.get(key, 0) + STEP ** 2
print("[check] hidden about", {k: round(v, 1) for k, v in spots.items() if v > .9})

if "--" in sys.argv:
    import bpy
    out = Path(sys.argv[sys.argv.index("--") + 1])
    out.mkdir(parents=True, exist_ok=True)
    xs, zs = np.arange(-75, 80, .2), np.arange(-72, 78, .2)
    X, Z = np.meshgrid(xs, zs)
    H, INSIDE, Y, R = height(X, Z, True)
    gz, gx = np.gradient(H, .2)
    n = np.stack([-gx, np.ones_like(H), -gz], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True)
    lit = np.clip(n @ (np.array([-.5, .75, -.45]) / 1.0), 0, 1)
    t = np.clip((H + 6) / 22, 0, 1)[..., None]
    c = (1 - t) * np.array([.25, .5, .35]) + t * np.array([.95, .85, .6])
    c = c * (.35 + .75 * lit[..., None])
    c[np.abs(INSIDE) < .12] = (1, .4, .1); c[np.abs(R) < .15] = (.9, 0, .9)
    band = np.abs(((H / 1.2) % 1) - .5) > .46
    c[band] *= .8
    im = bpy.data.images.new("map", len(xs), len(zs))
    im.pixels.foreach_set(np.concatenate([c, np.ones_like(H)[..., None]], -1).astype(np.float32).ravel())
    im.filepath_raw, im.file_format = str(out / "map.png"), "PNG"
    im.save()
print("[check]", len(bad), "bad")
