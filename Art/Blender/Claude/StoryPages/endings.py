"""The two endings: what they held on to, and what they let go. The stage's last choice picks one; the title screen follows."""
from inkkit import behind, bits, light, paint, rays, vignette  # noqa: F401
from telling import Panel, panel, tone

FULL = [(0, 0), (1920, 0), (1920, 1080), (0, 1080)]


def seen(p, name, **how):
    return tone(p.look(paint(name)), **how)


# ---- hold on: everything whole, everything still ---------------------------------------------------------------------------
@panel("EndHoldOn")
def threads():
    p = Panel("threads", [(40, 40), (1130, 40), (1060, 1040), (40, 1040)], view=(300, 420, 520), enter="fade", seconds=3.6, sound="Refuge")
    p.put(seen(p, "22", contrast=1.04), come=(.03, 0, 1.02))
    return p.put(light(p.w, p.h, "ffcf73", [(.8, .3, .6, .25)]), alpha=(0, .7), add=True)


@panel("EndHoldOn")
def still():
    p = Panel("still", [(1156, 40), (1880, 40), (1880, 1040), (1086, 1040)], view=(850, 590, 420), enter="up", seconds=4.2, sound="Reform")
    p.put(seen(p, "22", contrast=1.04), come=(0, -.03, 1.03))
    c = p.at(850, 535)
    return p.put(light(p.w, p.h, "ffd98a", [(*c, .22, .4)]), alpha=(0, .7), add=True)


@panel("EndHoldOn", 1)
def forever():
    p = Panel("forever", FULL, view=(836, 470, 1500), enter="fade", seconds=7., ink=0., sound="Travel", rest=1.08, big=1920, dense=1.)
    p.put(seen(p, "22"), come=(0, -.02, 1.02))
    p.put(light(p.w, p.h, "ffd98a", [(*p.at(842, 200), .08, .3), (*p.at(842, 560), .16, .35)]), alpha=(0, .7), add=True)
    return p.put(bits(p.w, p.h, "ember", 40, "ffdc92", .006, 211), come=(0, -.08, 1.0), alpha=(0, 1), add=True)


# ---- let go: wind, grass, morning ------------------------------------------------------------------------------------------
@panel("EndLetGo")
def laid_down():
    p = Panel("laid_down", [(40, 40), (1010, 40), (1080, 1040), (40, 1040)], view=(350, 690, 430), enter="fade", seconds=3.6, sound="Refuge")
    p.put(seen(p, "23", contrast=1.03), come=(.02, 0, 1.03))
    return p.put(light(p.w, p.h, "fff0c0", [(.9, .1, .7, .3)]), alpha=(0, .7), add=True)


@panel("EndLetGo")
def tree():
    p = Panel("tree", [(1036, 40), (1880, 40), (1880, 530), (1070, 530)], view=(960, 330, 560), enter="right", seconds=3.0, sound="Reform")
    return p.put(seen(p, "23", contrast=1.03), come=(-.03, 0, 1.02))


@panel("EndLetGo")
def grown_over():
    p = Panel("grown_over", [(1072, 556), (1880, 556), (1880, 1040), (1106, 1040)], view=(1372, 762, 470), enter="up", seconds=3.4, sound="Refuge")
    return p.put(seen(p, "23", contrast=1.03), come=(-.02, 0, 1.02))


@panel("EndLetGo", 1)
def morning():
    p = Panel("morning", FULL, view=(836, 470, 1500), enter="fade", seconds=7., ink=0., sound="Travel", rest=1.08, big=1920, dense=1.)
    p.put(seen(p, "23"), come=(.015, 0, 1.02))
    p.put(light(p.w, p.h, "ffe9b8", [(*p.at(1500, 330), .5, .28)]), alpha=(0, .7), add=True)
    return p.put(bits(p.w, p.h, "petal", 34, "fff4fb", .009, 223), come=(-.1, -.06, 1.0), alpha=(.2, 1))
