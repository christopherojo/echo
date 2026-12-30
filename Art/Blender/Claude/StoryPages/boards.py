"""
Where the panels lie on their pages, how they come and how long they play. What is in them: docs/design/story-boards-2.md.
The order here is the order on the page.
"""
EDGE, GAP = 26, 16


def rows(edges, *cuts):
    """
    Panels in rows on a page of 1920 x 1080. edges: heights of the lines between the rows at the page's left and right side.
    cuts: for each row where the lines between its panels meet the row's top and its bottom.
    """
    out = []
    for (top, low), row in zip(zip(edges, edges[1:]), cuts):
        lines = [(EDGE, EDGE)] + list(row) + [(1920 - EDGE, 1920 - EDGE)]
        at = lambda e, x: e[0] + (e[1] - e[0]) * x / 1920
        for i, (a, b) in enumerate(zip(lines, lines[1:])):
            l, r = GAP / 2 if i else 0, GAP / 2 if i < len(lines) - 2 else 0
            t, u = GAP / 2 if top is not edges[0] else 0, GAP / 2 if low is not edges[-1] else 0
            out.append([(a[0] + l, at(top, a[0]) + t), (b[0] - r, at(top, b[0]) + t), (b[1] - r, at(low, b[1]) - u), (a[1] + l, at(low, a[1]) - u)])
    return out


TOP, LOW = (EDGE, EDGE), (1080 - EDGE, 1080 - EDGE)


def page(shapes, *panels):
    """panels: name, how it comes, seconds, and what else a panel knows (shake, sound, ink)."""
    assert len(shapes) == len(panels)
    return [(name, dict(corners=shape, enter=enter, seconds=seconds, **(more[0] if more else {}))) for shape, (name, enter, seconds, *more) in zip(shapes, panels)]


def journey(edge, first, second, sound="Travel", ways=("down", "ink", "right"), before="memory", also=()):
    """What the point just won remembers (memories.py), where its light points; then the land, and who waits there. also: a panel ahead of the memory."""
    past = ("memory", "fade", 4.0, dict(sound="WakingGather", ink=0.)) if before == "memory" else (before, "left", 2.8, dict(sound="Reform"))
    return [page(rows([TOP, edge, LOW], [*also[1:], first], [second]), *also[:1], past, ("map", ways[0], 3.0), ("land", ways[1], 3.6, dict(sound=sound)), ("waits", ways[2], 3.2))]


BOARDS = {
    "Awakening": [
        page(rows([TOP, LOW], []), ("young", "fade", 4.6, dict(sound="WardRise"))),
        page(rows([TOP, (548, 532), LOW], [(968, 952)], [(952, 968)]),
             ("reign1", "fade", 2.1, dict(sound="HighWind")), ("reign2", "cut", 2.1), ("reign3", "cut", 2.1, dict(shake=.15)), ("reign4", "cut", 2.4, dict(shake=.35, sound="WoodLash"))),
        page(rows([TOP, (474, 444), LOW], [(968, 952)], [(800, 750)]),
             ("before", "up", 2.6), ("worse", "cut", 2.2, dict(shake=.2, sound="WoodLash")),
             ("cross", "left", 3.0, dict(shake=.25, sound="Cut")), ("given", "right", 4.0)),
        page(rows([TOP, LOW], []), ("draws", "fade", 6.0, dict(shake=.35, sound="WardRise"))),
        page(rows([TOP, LOW], [(740, 660)]),
             ("leaves", "fade", 2.8, dict(sound="HighWind")), ("gone", "cut", 3.8, dict(shake=.8, sound="RootTear"))),
        page(rows([TOP, (530, 500), LOW], [(1130, 1210)], []),
             ("behind", "fade", 3.2, dict(sound="HighWind")), ("blow", "cut", 2.2, dict(shake=1., sound="Finisher")), ("stolen", "left", 3.2)),
        page([[(EDGE, EDGE), (1196, EDGE), (1130, 1080 - EDGE), (EDGE, 1080 - EDGE)], [(1212, EDGE), (1894, EDGE), (1894, 536), (1179, 516)], [(1178, 532), (1894, 552), (1894, 1080 - EDGE), (1146, 1080 - EDGE)]],
             ("accused", "cut", 4.2, dict(shake=.5, sound="Finisher")), ("look", "fade", 2.8), ("masked", "cut", 2.0, dict(sound="Cut"))),
        page(rows([TOP, (600, 556), LOW], [], [(900, 960)]),
             ("flee", "ink", 3.3, dict(sound="Travel")), ("follows", "right", 2.6, dict(shake=.2)), ("stand", "fade", 2.8, dict(sound="HighWind"))),
        page(rows([TOP, (470, 510), LOW], [(1010, 940)], [(860, 930)]),
             ("battle", "left", 2.6, dict(shake=.5, sound="Cut")), ("felled", "cut", 2.2, dict(shake=1., sound="Finisher")), ("dead", "fade", 3.2), ("graves", "fade", 3.2, dict(sound="HighWind"))),
        page(rows([TOP, (470, 440), LOW], [(640, 600), (1270, 1310)], []),
             ("tries", "left", 2.6), ("worn", "cut", 2.6, dict(sound="Refuge")), ("cracks", "cut", 2.6, dict(shake=.5, sound="ShieldCrack")), ("bursts", "cut", 3.0, dict(shake=1., sound="Reform"))),
        page(rows([TOP, (500, 470), LOW], [(1000, 940)], []),
             ("scatter", "down", 3.0), ("loose", "fade", 3.0, dict(shake=.4, sound="RootTear")), ("reaches", "ink", 5.2, dict(shake=.3, sound="ShellShatter"))),
        page(rows([TOP, (556, 530), LOW], [(985, 950)], [(950, 985)]),
             ("age1", "up", 1.8, dict(sound="HighWind")), ("age2", "up", 2.2), ("age3", "up", 2.2), ("age4", "up", 2.6)),
        page(rows([TOP, (574, 540), LOW], [(700, 640)], [(430, 470), (850, 890)]),
             ("kept", "fade", 2.4), ("remembers", "ink", 4.8, dict(sound="WakingGather")), ("eyes1", "cut", 1.4), ("eyes2", "cut", 1.6), ("wakes", "fade", 3.6, dict(sound="Refuge"))),
    ],
    "WarFront": journey((520, 556), (850, 910), (1190, 1130)),
    "SaltPans": journey((540, 500), (1330, 1280), (1130, 1180), ways=("up", "ink", "left"), also=(("won", "left", 2.8, dict(sound="Reform")), (640, 700))),
    "Greenwood": journey((506, 550), (900, 950), (1210, 1140), ways=("right", "ink", "up")),
    "Highmarch": journey((550, 520), (900, 840), (1150, 1200), "HighWind", ways=("down", "left", "fade")),
    "MusterGround": journey((530, 500), (820, 880), (1180, 1110), "HighWind", ways=("right", "ink", "left"), before="won"),
    "BuriedPass": journey((500, 540), (780, 840), (1200, 1130), "HighWind", ways=("up", "ink", "right"), before="won"),
    "Ashforge": journey((540, 510), (930, 880), (1120, 1180), ways=("right", "left", "up")),
    "LastSpan": journey((506, 546), (900, 850), (1080, 1150), "HighWind", ways=("up", "ink", "right")),
    "Fenlight": journey((510, 550), (880, 940), (1090, 1030), "Refuge", ways=("down", "ink", "fade"), before="won"),
    "FenFerry": journey((546, 510), (890, 950), (1170, 1100), "Refuge", ways=("right", "ink", "up")),
    "LostValley": journey((540, 510), (920, 860), (1110, 1170), "HighWind", ways=("up", "fade", "ink"), before="won"),
    "OldCapital": journey((516, 552), (900, 960), (1250, 1180), ways=("right", "ink", "fade")),
    "LastWatch": [
        page(rows([TOP, (450, 450), LOW], [(960, 960)], [(1180, 1230)]),
             ("remembered", "fade", 3.0, dict(sound="HighWind", ink=0.)), ("truly", "cut", 4.6, dict(shake=.8, sound="Finisher")), ("refused", "left", 4.2, dict(sound="KeeperTell")), ("strikes", "cut", 1.8, dict(shake=1., sound="Finisher"))),
        page(rows([TOP, (560, 530), LOW], [(980, 920)], [(560, 590), (1100, 1060)]),
             ("made", "ink", 3.6, dict(sound="WakingGather")), ("well", "fade", 2.6, dict(sound="Refuge")), ("splits", "cut", 2.0, dict(shake=.4, sound="Chain")), ("gone", "cut", 2.6, dict(shake=.8, sound="Reform")), ("now", "right", 3.8, dict(sound="KeeperTell"))),
    ],
    "LastChoice": [
        page(rows([TOP, (450, 450), LOW], [], [(960, 960)]),
             ("out", "fade", 4.4, dict(sound="Reform")), ("keep", "left", 3.8, dict(sound="Chain")), ("give", "right", 3.8, dict(sound="Refuge"))),
    ],
    "EndHoldOn": [
        page(rows([TOP, (560, 530), LOW], [(960, 1040)], [(660, 640), (1280, 1262)]),
             ("crowned", "left", 3.8, dict(sound="Reform")), ("back", "right", 3.4), ("again1", "up", 2.2), ("again2", "up", 2.2), ("again3", "up", 3.0)),
        page(rows([TOP, LOW], []), ("bound", "fade", 7., dict(sound="Refuge"))),
    ],
    "EndLetGo": [
        page(rows([TOP, (540, 510), LOW], [(900, 980)], [(1010, 930)]),
             ("laid", "left", 3.4), ("dark", "right", 3.2, dict(sound="HighWind")), ("goes", "fade", 4.), ("rest", "right", 3.4)),
        page(rows([TOP, (400, 400), LOW], [(660, 640), (1280, 1262)], []),
             ("year1", "fade", 2.), ("year2", "fade", 2.), ("year3", "fade", 2.4), ("morning", "ink", 7., dict(sound="Refuge"))),
    ],
}
from endboards import ENDINGS  # noqa: E402  the pages of the end, drawn anew: they take the place of those above
BOARDS.update(ENDINGS)
