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
    past = ("memory", "fade", 4.4, dict(sound="WakingGather", ink=0.)) if before == "memory" else (before, "left", 2.8, dict(sound="Reform"))
    return [page(rows([TOP, edge, LOW], [*also[1:], first], [second]), *also[:1], past, ("map", ways[0], 3.4), ("land", ways[1], 3.6, dict(sound=sound)), ("waits", ways[2], 3.2))]


BOARDS = {
    "Awakening": [
        page(rows([TOP, (640, 590), LOW], [], [(660, 620), (1290, 1262)]),
             ("king", "fade", 4.2, dict(sound="HighWind")), ("before", "up", 3.0), ("worse", "cut", 2.4, dict(shake=.35, sound="WoodLash")), ("gone", "cut", 3.0, dict(shake=.6, sound="RootTear"))),
        page(rows([TOP, (560, 612), LOW], [], [(1120, 1040)]),
             ("spreads", "ink", 5.6), ("cross", "left", 4.2, dict(shake=.25, sound="Cut")), ("given", "right", 3.0)),
        page(rows([TOP, (566, 530), LOW], [(1130, 1210)], [(1040, 960)]),
             ("behind", "fade", 3.8, dict(sound="HighWind")), ("blow", "cut", 2.4, dict(shake=1., sound="Finisher")), ("stolen", "left", 3.6), ("blamed", "right", 3.2)),
        page(rows([TOP, (556, 590), LOW], [(760, 840)], [(1010, 930)]),
             ("tries", "left", 3.4), ("bursts", "cut", 2.8, dict(shake=1., sound="Reform")), ("scatter", "down", 3.6), ("loose", "fade", 3.6, dict(shake=.4, sound="RootTear"))),
        page(rows([TOP, (516, 548), LOW], [], [(478, 470), (952, 960), (1420, 1440)]),
             ("reaches", "ink", 5.6, dict(sound="HighWind")), ("age1", "up", 2.2), ("age2", "up", 2.8), ("age3", "up", 2.6), ("age4", "up", 3.4)),
        page(rows([TOP, (574, 540), LOW], [(700, 640)], [(430, 470), (850, 890)]),
             ("kept", "fade", 3.0), ("remembers", "ink", 5.6, dict(sound="WakingGather")), ("eyes1", "cut", 1.6), ("eyes2", "cut", 1.8), ("wakes", "fade", 4.4, dict(sound="Refuge"))),
    ],
    "WarFront": journey((520, 556), (850, 910), (1190, 1130)),
    "SaltPans": journey((540, 500), (1330, 1280), (1130, 1180), ways=("up", "ink", "left"), also=(("won", "left", 2.8, dict(sound="Reform")), (640, 700))),
    "Greenwood": journey((506, 550), (900, 950), (1210, 1140), ways=("right", "ink", "up")),
    "Highmarch": journey((550, 520), (900, 840), (1150, 1200), "HighWind", ways=("down", "left", "fade")),
    "BuriedPass": journey((500, 540), (780, 840), (1200, 1130), "HighWind", ways=("up", "ink", "right"), before="won"),
    "Ashforge": journey((540, 510), (930, 880), (1120, 1180), ways=("right", "left", "up")),
    "Fenlight": journey((510, 550), (880, 940), (1090, 1030), "Refuge", ways=("down", "ink", "fade")),
    "LostValley": journey((540, 510), (920, 860), (1110, 1170), "HighWind", ways=("up", "fade", "ink")),
    "OldCapital": journey((516, 552), (900, 960), (1250, 1180), ways=("right", "ink", "fade")),
    "LastWatch": [
        page(rows([TOP, (530, 530), LOW], [(960, 960)], [(1040, 960)]),
             ("remembered", "fade", 3.8, dict(sound="HighWind", ink=0.)), ("truly", "cut", 5.4, dict(shake=.8, sound="Finisher")), ("why", "fade", 5.0, dict(sound="SfxHeartbeat")), ("now", "right", 3.8, dict(sound="KeeperTell"))),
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
