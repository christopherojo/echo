"""The first step of the two Hounds: three outlines of the same dog, before anything is modelled.

blender -b --python-exit-code 1 -P outline.py -- preview <folder>
A: a wind hound (deep keel, high tuck, arched loin). B: a shepherd (level back, ruff, brush). C: the hare's build on dog's legs
(two great shells, an open lantern of ribs between them). build.py models the one that was chosen.
"""
import sys
from pathlib import Path
sys.path[:0] = [str(Path(__file__).resolve().parents[1] / k) for k in (".", "HighmarchFoes", "FenlightFoes", "GreenwoodFoes")]
from woodfoes import *

VARIANTS = {
    "A_wind": dict(
        girth=((-.80, .05, .07, 1.33), (-.70, .13, .16, 1.30), (-.52, .17, .21, 1.29), (-.28, .13, .15, 1.36), (-.06, .15, .19, 1.33), (.18, .20, .30, 1.21), (.38, .21, .35, 1.14), (.56, .16, .27, 1.16), (.68, .08, .12, 1.22)),
        neck=((0, .46, 1.30), (0, .66, 1.50), (0, .80, 1.74)), thick=(.17, .11, .085), skull=(0, .84, 1.80), muzzle=(.44, -.13), brow=.085, snout=.040,
        ear=(.30, .11, -.10), tail=((0, -.76, 1.32), (0, -.98, 1.10), (0, -1.10, .82), (0, -1.28, .72), (0, -1.42, .86)), brush=(.040, .034, .030, .024, .006),
        fore=((.15, .36, 1.16), (.17, .30, .82), (.155, .34, .24), (.155, .42, .04)), hind=((.13, -.50, 1.25), (.17, -.34, .86), (.155, -.74, .43), (.155, -.66, .04)), bulk=(.115, .15), shells=0, ruff=0),
    "B_shepherd": dict(
        girth=((-.78, .08, .10, 1.28), (-.66, .17, .20, 1.24), (-.46, .19, .24, 1.24), (-.22, .175, .20, 1.25), (.02, .19, .24, 1.23), (.22, .21, .29, 1.20), (.40, .21, .31, 1.18), (.56, .16, .24, 1.20), (.66, .08, .12, 1.26)),
        neck=((0, .46, 1.30), (0, .64, 1.46), (0, .74, 1.62)), thick=(.24, .19, .13), skull=(0, .80, 1.66), muzzle=(.36, -.12), brow=.115, snout=.052,
        ear=(.20, .12, .02), tail=((0, -.76, 1.28), (0, -.96, 1.10), (0, -1.10, .86), (0, -1.28, .74), (0, -1.46, .84)), brush=(.06, .10, .12, .10, .01),
        fore=((.16, .36, 1.10), (.18, .30, .78), (.165, .33, .22), (.165, .41, .04)), hind=((.15, -.48, 1.18), (.19, -.32, .80), (.17, -.66, .38), (.17, -.60, .04)), bulk=(.13, .17), shells=0, ruff=1),
    "C_lantern": dict(
        girth=((-.74, .05, .07, 1.34), (-.62, .13, .16, 1.31), (-.46, .15, .18, 1.31), (-.26, .115, .125, 1.365), (-.04, .165, .20, 1.31), (.14, .215, .30, 1.21), (.30, .215, .335, 1.165), (.48, .16, .28, 1.18), (.62, .08, .13, 1.24)),
        neck=((0, .44, 1.32), (0, .62, 1.54), (0, .76, 1.80)), thick=(.16, .10, .08), skull=(0, .81, 1.86), muzzle=(.42, -.16), brow=.088, snout=.040,
        ear=(.36, .13, -.16), tail=((0, -.72, 1.34), (0, -.94, 1.24), (0, -1.16, 1.02), (0, -1.38, .98), (0, -1.54, 1.14)), brush=(.036, .030, .034, .040, .006),
        fore=((.16, .40, 1.15), (.175, .30, .82), (.155, .35, .24), (.155, .43, .04)), hind=((.14, -.46, 1.27), (.185, -.27, .87), (.16, -.73, .44), (.16, -.64, .04)), bulk=(.10, .12), shells=1, ruff=0),
}
INK, MASS, SHELL, HOOP = lin("241d2c"), lin("5b4a50"), lin("e6dccb"), lin("c79a4a")

def curve(points, n=6):
    q = [V(p) for p in points]
    q = [q[0] * 2 - q[1]] + q + [q[-1] * 2 - q[-2]]
    out = []
    for i in range(1, len(q) - 2):
        for k in range(n):
            t = k / n
            out.append(.5 * (2 * q[i] + (q[i + 1] - q[i - 1]) * t + (2 * q[i - 1] - 5 * q[i] + 4 * q[i + 1] - q[i + 2]) * t * t + (3 * q[i] - q[i - 1] - 3 * q[i + 1] + q[i + 2]) * t ** 3))
    return out + [q[-2]]

def block(v, flat):
    """One variant from tubes and shells. flat: everything one ink, for the outline alone."""
    ink = lambda c: INK if flat else c
    n = None
    def at(th, y, out=0.):
        g = v["girth"]
        y = max(g[0][0], min(g[-1][0], y))
        i = next(k for k in range(len(g) - 1) if y <= g[k + 1][0])
        t = (y - g[i][0]) / (g[i + 1][0] - g[i][0])
        t = t * t * (3 - 2 * t)
        w, h, c = (lerp(g[i][k], g[i + 1][k], t) for k in (1, 2, 3))
        return V((sin(radians(th)) * (w + out), y, c + cos(radians(th)) * (h + out)))
    ys = steps(-.78, .64, 30)
    openings = (-.16, .24)
    rings([[at(th, y, -.045 if openings[0] < y < openings[1] else 0) for th in range(0, 360, 15)] for y in ys], ink(MASS), n, bevel=0)
    for y in steps(-.13, .22, 4):
        band((0, y, at(0, y).z - (at(0, y).z - at(180, y).z) / 2), (0, 1, 0), 1, 1.0001, .017, ink(HOOP), n, 24) if False else rings([[at(th, y + dy, out) for th in range(0, 360, 15)] for dy, out in ((-.017, 0), (-.017, .014), (.017, .014), (.017, 0))], ink(HOOP), n, closed=True, bevel=0)
    for s in (-1, 1):
        lathe(at(90 * s, .06, -.09), (s, 0, 0), ((0, .15), (.05, .13), (.085, .07)), GLOW, n, 16, mat="glow", tone=(1, 1), jitter=0)
    for th0, th1, y0, y1, out in ((-42, 42, -.60, .50, .018), (120, 240, .22, .62, .016), (60, 300, .40, .62, .014)):
        rows = [[(at(th, y, out), V((sin(radians(th)), 0, cos(radians(th))))) for y in steps(y0, y1, 10)] for th in steps(th0, th1, 10)]
        sheet(rows, ink(SHELL), n, .02, False)
    # neck, head
    line = curve(v["neck"], 6)
    q = len(line) - 1
    tube(line, [lerp(v["thick"][0], v["thick"][1], min(1, 2 * k / q)) if 2 * k < q else lerp(v["thick"][1], v["thick"][2], 2 * k / q - 1) for k in range(q + 1)], ink(MASS if not v["ruff"] else SHELL), n, n=14, bevel=0)
    s0, (far, drop), b, m = V(v["skull"]), v["muzzle"], v["brow"], v["snout"]
    f = V((0, far, drop)).normalized()
    u = V((0, -f.z, f.y))
    L = math.hypot(far, drop)
    oval_ = lambda d, w, h, lift: [s0 + f * d + X * cos(a) * w + u * (lift + sin(a) * h) for a in [2 * pi * k / 14 for k in range(14)]]
    rings([oval_(-b * 1.1, b * .5, b * .5, -.01), oval_(-b * .6, b * .9, b * .95, 0), oval_(.02, b, b * 1.02, 0), oval_(L * .30, b * .84, b * .86, -.008), oval_(L * .46, m * 1.35, m * 1.35, -.022), oval_(L * .85, m, m * .95, -.026), oval_(L, m * .62, m * .6, -.022)], ink(SHELL), n, bevel=0)
    for s in (-1, 1):
        long, wide, back = v["ear"]
        a = s0 + V((s * b * .62, -.02, b * .7))
        tip = a + V((s * long * .30, back, long))
        hull([a + V((s * x, y, 0)) for x, y in ((-.03, .02), (.05, .0), (.0, -.05))] + [a.lerp(tip, .42) + V((s * x, y, 0)) for x, y in ((-wide * .42, .03), (wide * .42, .0), (0, -.03))] + [tip], ink(SHELL), n, bevel=0)
    tail = curve(v["tail"], 5)
    q = len(tail) - 1
    r = v["brush"]
    tube(tail, [lerp(r[int(4 * k / q)], r[min(4, int(4 * k / q) + 1)], 4 * k / q % 1) for k in range(q + 1)], ink(SHELL if v["ruff"] else MASS), n, n=10, bevel=0)
    for s in (-1, 1):
        for name, r0, r1 in (("fore", v["bulk"][0], .046), ("hind", v["bulk"][1], .050)):
            p = [V((s * x, y, z)) for x, y, z in v[name]]
            tube([p[0] + Z * .06, p[0].lerp(p[1], .4), p[1]], (r0, r0 * .86, r1 * 1.15), ink(SHELL), n, n=12, flat=.7, bevel=0)
            tube([p[1], p[1].lerp(p[2], .35), p[2]], (r1 * 1.2, r1 * (1.15 if name == "fore" else 1.3), .030), ink(MASS), n, n=10, bevel=0)
            tube([p[2], p[3]], (.034, .034), ink(SHELL), n, n=10, bevel=0)
            hull([p[3] + V((x, y, z)) for x in (-.05, .05) for y, z in ((-.05, -.04), (-.04, .035), (.05, .035), (.12, -.005), (.12, -.04))], ink(MASS), n, bevel=.01)
            if v["shells"]:
                c = (p[0].lerp(p[1], .30) if name == "hind" else p[0] + V((0, .0, .02))) + X * s * .035
                ry, rz = (.235, .25) if name == "hind" else (.155, .215)
                hull([c + V((s * .075 * math.sqrt(max(0, 1 - q * q)), cos(a) * ry * q, sin(a) * rz * q)) for q in (1., .85, .6, .3) for a in [2 * pi * k / 18 for k in range(18)]], ink(SHELL), n, bevel=0)

for flat in (True, False):
    for name, v in VARIANTS.items():
        BODY.clear(), WEAPON.clear()
        start("OL", "ffd27a", 5)
        rig = skeleton([("root", (0, 0, 0), (0, 0, .2), None)])
        block(v, flat)
        o = joined(BODY, name)
        o.parent = rig
        view = Preview(rig, (o,), (760, 640), line=.006)
        bpy.context.scene.world.node_tree.nodes["Background"].inputs[0].default_value = (*lin("cfc6d8"), 1)
        for shot, yaw, scale, lift in (("side", 90, 3.1, .05), ("front34", 42, 3.0, .3), ("game", 70, 3.6, .554)):
            view.shot(f"outline_{'flat' if flat else 'mass'}_{name}_{shot}", yaw, (0, -.15, 1.0), scale, lift)
