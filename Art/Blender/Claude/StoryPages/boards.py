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
SHEET = [(EDGE, EDGE), (1920 - EDGE, EDGE), (1920 - EDGE, 1080 - EDGE), (EDGE, 1080 - EDGE)]


def beside(shape, top, low):
    """Cuts a panel from its upper side at x = top to its lower side at x = low. -> the left part, the right part"""
    (a, b, c, d), on = shape, lambda p, q, x: (x, p[1] + (q[1] - p[1]) * (x - p[0]) / (q[0] - p[0]))
    return [a, on(a, b, top - GAP / 2), on(d, c, low - GAP / 2), d], [on(a, b, top + GAP / 2), b, c, on(d, c, low + GAP / 2)]


def above(shape, left, right):
    """Cuts a panel from its left side at y = left to its right side at y = right. -> the upper part, the lower part"""
    (a, b, c, d), on = shape, lambda p, q, y: (p[0] + (q[0] - p[0]) * (y - p[1]) / (q[1] - p[1]), y)
    return [a, b, on(b, c, right - GAP / 2), on(a, d, left - GAP / 2)], [on(a, d, left + GAP / 2), on(b, c, right + GAP / 2), c, d]


def tall_left(cut, cross):
    """A panel as high as the page, and two to the right of it. cut: where the line between them meets the page's top and bottom; cross: where the two others meet, left and right."""
    one, rest = beside(SHEET, *cut)
    return [one, *above(rest, *cross)]


def tall_right(cut, cross):
    """The same the other way round: a small one, the tall one, and the second small one under the first."""
    rest, one = beside(SHEET, *cut)
    first, last = above(rest, *cross)
    return [first, one, last]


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
    # Between the stages: the king with the guard who has just fallen, what an echo is, what happened to you and the friend, the way, the land. Nobody shows who waits there.
    "WarFront": [
        page(tall_left((1150, 1080), (530, 500)),
             ("rests", "fade", 3.8, dict(sound="Refuge")), ("gives", "left", 2.8, dict(sound="Reform")), ("turns", "up", 2.8, dict(sound="Travel"))),
        page(rows([TOP, (440, 470), LOW], [(850, 800)], []),
             ("king", "fade", 3.0, dict(sound="WakingGather", ink=0.)), ("caught", "fade", 3.4, dict(ink=0.)), ("back", "fade", 4.0, dict(ink=0.))),
        page(rows([TOP, (560, 590), LOW], [(880, 940)], [(560, 510)]),
             ("found", "fade", 3.4, dict(sound="HighWind")), ("echo", "fade", 3.8), ("map", "up", 2.0), ("land", "ink", 2.8, dict(sound="Travel"))),
    ],
    "SaltPans": [
        page(rows([TOP, (560, 600), LOW], [], [(880, 940)]),
             ("lowers", "left", 4.0, dict(sound="HighWind")), ("knows", "fade", 3.2, dict(sound="Refuge")), ("gives", "up", 2.6, dict(sound="Reform"))),
        page(rows([TOP, (500, 470), LOW], [(880, 830)], []),
             ("king", "fade", 3.2, dict(sound="WakingGather", ink=0.)), ("teaches", "fade", 3.6, dict(ink=0.)), ("pointed", "fade", 4.0, dict(sound="Finisher", ink=0.))),
        page(tall_left((940, 1010), (420, 450)),
             ("sees", "fade", 3.6, dict(sound="HighWind")), ("map", "right", 2.2), ("land", "ink", 3.2, dict(sound="Travel"))),
    ],
    "Greenwood": [
        page(rows([TOP, (430, 470), LOW], [], [(1190, 1130)]),
             ("sinks", "fade", 3.0, dict(sound="HighWind")), ("carries", "right", 3.6, dict(sound="Refuge")), ("gives", "ink", 2.8, dict(sound="Reform"))),
        page(tall_right((800, 760), (470, 440)),
             ("king", "fade", 3.0, dict(sound="WakingGather", ink=0.)), ("lights", "fade", 4.4, dict(ink=0.)), ("flies", "fade", 3.4, dict(ink=0.))),
        page(rows([TOP, (610, 570), LOW], [], [(540, 590)]),
             ("echo", "left", 4.2, dict(sound="Refuge")), ("map", "right", 2.2), ("land", "ink", 3.2, dict(sound="Travel"))),
    ],
    "Highmarch": [
        page(tall_left((860, 930), (580, 550)),
             ("stills", "fade", 3.8, dict(sound="HighWind")), ("gives", "left", 2.8, dict(sound="Reform")), ("grows", "up", 2.8, dict(sound="Refuge"))),
        page(rows([TOP, (500, 540), LOW], [(880, 940)], [(1060, 1000)]),
             ("king", "fade", 2.6, dict(sound="WakingGather", ink=0.)), ("rings", "fade", 3.0, dict(sound="RootTear", ink=0.)), ("runs", "fade", 3.2, dict(ink=0.)), ("pleads", "fade", 3.2, dict(ink=0.))),
        page(rows([TOP, (600, 560), LOW], [(1330, 1280)], []),
             ("listen", "fade", 3.4, dict(sound="Refuge")), ("map", "down", 2.2), ("land", "left", 3.2, dict(sound="HighWind"))),
    ],
    "MusterGround": [
        page([[(EDGE, EDGE), (1090, EDGE), (1040, 1080 - EDGE), (EDGE, 1080 - EDGE)], [(1106, EDGE), (1920 - EDGE, EDGE), (1920 - EDGE, 1080 - EDGE), (1056, 1080 - EDGE)]],
             ("leave", "fade", 5.2, dict(sound="WakingGather", ink=0.)), ("king", "fade", 4.4, dict(sound="HighWind", ink=0.))),
        page(rows([TOP, (606, 574), LOW], [(1130, 1190)], []),
             ("table", "left", 4.6, dict(sound="HighWind")), ("pieces", "right", 3.2, dict(sound="Reform")), ("land", "ink", 3.4, dict(sound="HighWind"))),
    ],
    "BuriedPass": [
        page([[(EDGE, EDGE), (700, EDGE), (640, 1080 - EDGE), (EDGE, 1080 - EDGE)], [(716, EDGE), (1920 - EDGE, EDGE), (1920 - EDGE, 640), (682, 612)], [(681, 628), (1920 - EDGE, 656), (1920 - EDGE, 1080 - EDGE), (656, 1080 - EDGE)]],
             ("won", "left", 3.2, dict(sound="HighWind")), ("bows", "fade", 4.4, dict(sound="Refuge")), ("gives", "right", 2.8, dict(sound="Reform"))),
        page(rows([TOP, (470, 500), LOW], [(960, 900)], []),
             ("king", "fade", 3.6, dict(sound="WakingGather", ink=0.)), ("retreat", "fade", 3.2, dict(ink=0.)), ("letter", "fade", 4.6, dict(sound="Refuge", ink=0.))),
        page(rows([TOP, (610, 580), LOW], [], [(620, 580)]),
             ("quiet", "fade", 4.4, dict(sound="HighWind")), ("map", "up", 2.4), ("land", "ink", 3.2, dict(sound="HighWind"))),
    ],
    "TangledMile": [
        page([[(EDGE, EDGE), (906, EDGE), (846, 1080 - EDGE), (EDGE, 1080 - EDGE)], [(922, EDGE), (1920 - EDGE, EDGE), (1920 - EDGE, 556), (892, 530)], [(891, 546), (1920 - EDGE, 572), (1920 - EDGE, 1080 - EDGE), (862, 1080 - EDGE)]],
             ("runs_down", "left", 3.4, dict(sound="Chain")), ("opens", "right", 3.0, dict(shake=.2, sound="WardRise")), ("gives", "fade", 2.8, dict(sound="Reform"))),
        page(rows([TOP, (540, 510), LOW], [(1030, 970)], []),
             ("king", "fade", 4.2, dict(sound="WakingGather", ink=0.)), ("bars", "fade", 3.8, dict(ink=0.)), ("leap", "fade", 4.0, dict(sound="Travel", ink=0.))),
        page([[(EDGE, EDGE), (1076, EDGE), (1136, 1080 - EDGE), (EDGE, 1080 - EDGE)], [(1092, EDGE), (1920 - EDGE, EDGE), (1920 - EDGE, 430), (1117, 456)], [(1118, 472), (1920 - EDGE, 446), (1920 - EDGE, 1080 - EDGE), (1152, 1080 - EDGE)]],
             ("hands", "fade", 4.8, dict(sound="Refuge")), ("map", "down", 2.4), ("land", "ink", 3.2, dict(sound="Travel"))),
    ],
    "Ashforge": [
        page([[(EDGE, EDGE), (690, EDGE), (630, 1080 - EDGE), (EDGE, 1080 - EDGE)], [(706, EDGE), (1920 - EDGE, EDGE), (1920 - EDGE, 1080 - EDGE), (646, 1080 - EDGE)]],
             ("delivers", "left", 3.8, dict(sound="Travel")), ("reads", "fade", 7.0, dict(sound="Refuge"))),
        page(rows([TOP, (560, 590), LOW], [(1190, 1130)], [(600, 560)]),
             ("fire", "fade", 3.8, dict(sound="HighWind")), ("echo", "right", 3.2, dict(sound="Cut")), ("map", "up", 2.0), ("land", "ink", 2.2, dict(sound="Travel"))),
    ],
    "LastSpan": [
        page(rows([TOP, (610, 580), LOW], [], [(1010, 960)]),
             ("uncurls", "fade", 4.0, dict(sound="Refuge")), ("gives", "left", 3.0, dict(sound="Reform")), ("bread", "right", 2.8)),
        page(rows([TOP, (556, 530), LOW], [(1100, 1040)], []),
             ("king", "fade", 4.4, dict(sound="WakingGather", ink=0.)), ("swords", "fade", 3.2, dict(sound="Cut", ink=0.)), ("taken", "fade", 3.8, dict(sound="KeeperTell", ink=0.))),
        page([[(EDGE, EDGE), (1128, EDGE), (1068, 1080 - EDGE), (EDGE, 1080 - EDGE)], [(1144, EDGE), (1920 - EDGE, EDGE), (1920 - EDGE, 454), (1118, 480)], [(1117, 496), (1920 - EDGE, 470), (1920 - EDGE, 1080 - EDGE), (1084, 1080 - EDGE)]],
             ("fits", "left", 4.6, dict(sound="ShieldCrack")), ("map", "up", 2.6), ("land", "ink", 3.2, dict(sound="HighWind"))),
    ],
    "Fenlight": [
        page([[(EDGE, EDGE), (880, EDGE), (820, 1080 - EDGE), (EDGE, 1080 - EDGE)], [(896, EDGE), (1920 - EDGE, EDGE), (1920 - EDGE, 516), (868, 542)], [(867, 558), (1920 - EDGE, 532), (1920 - EDGE, 1080 - EDGE), (836, 1080 - EDGE)]],
             ("lets_down", "down", 3.6, dict(sound="Chain")), ("looks", "right", 2.8), ("gives", "fade", 2.4, dict(sound="Reform"))),
        page(rows([TOP, (530, 556), LOW], [(1130, 1070)], [(800, 860)]),
             ("king", "fade", 3.6, dict(sound="WakingGather", ink=0.)), ("crowd", "fade", 2.6, dict(ink=0.)), ("cuts", "fade", 2.2, dict(shake=.4, sound="Chain", ink=0.)), ("far", "fade", 3.4, dict(sound="HighWind", ink=0.))),
        page(rows([TOP, (650, 626), LOW], [], [(640, 680), (1210, 1170)]),
             ("edge", "ink", 3.4, dict(sound="HighWind")), ("echo", "right", 3.0), ("friend", "fade", 2.6, dict(sound="Refuge")), ("land", "ink", 2.4)),
    ],
    "FenFerry": [
        page(rows([TOP, (600, 566), LOW], [(1180, 1120)], []),
             ("folds", "fade", 3.8, dict(sound="Refuge")), ("gives", "right", 2.8, dict(sound="Reform")), ("follows", "ink", 3.4)),
        page(rows([TOP, (500, 476), LOW], [(1010, 1060)], []),
             ("king", "fade", 4.0, dict(sound="WakingGather", ink=0.)), ("thousand", "fade", 3.8, dict(ink=0.)), ("takes", "fade", 4.2, dict(sound="KeeperTell", ink=0.))),
        page(rows([TOP, (600, 570), LOW], [(1200, 1150)], []),
             ("cold", "left", 4.4), ("map", "right", 2.4), ("land", "ink", 3.2, dict(sound="Refuge"))),
    ],
    "LostValley": [
        page(rows([TOP, LOW], [(1200, 1110)]),
             ("sits", "left", 4.4, dict(sound="Refuge")), ("gives", "right", 3.2, dict(sound="Reform"))),
        page(rows([TOP, (500, 530), LOW], [(980, 930)], [(840, 900)]),
             ("king", "fade", 3.8, dict(sound="WakingGather", ink=0.)), ("seat", "fade", 3.4, dict(ink=0.)), ("back", "fade", 2.2, dict(sound="HighWind", ink=0.)), ("passenger", "fade", 2.6, dict(sound="KeeperTell", ink=0.))),
        page(rows([TOP, (560, 534), LOW], [(1130, 1070)], [(600, 650)]),
             ("over", "ink", 3.4, dict(sound="Travel")), ("echo", "right", 3.6, dict(sound="Refuge")), ("map", "up", 2.2), ("land", "fade", 2.8, dict(sound="HighWind"))),
    ],
    "OldCapital": [
        page(rows([TOP, (640, 610), LOW], [], []),
             ("lie_down", "fade", 4.6, dict(sound="Refuge")), ("gives", "up", 3.0, dict(sound="Reform"))),
        page([[(EDGE, EDGE), (1130, EDGE), (1103, 476), (EDGE, 500)], [(EDGE, 516), (1102, 492), (1070, 1080 - EDGE), (EDGE, 1080 - EDGE)], [(1146, EDGE), (1920 - EDGE, EDGE), (1920 - EDGE, 1080 - EDGE), (1086, 1080 - EDGE)]],
             ("king", "fade", 4.0, dict(sound="WakingGather", ink=0.)), ("wag", "fade", 4.2, dict(sound="KeeperTell", ink=0.)), ("worn", "fade", 3.6, dict(sound="Reform", ink=0.))),
        page(rows([TOP, (570, 600), LOW], [(1120, 1060)], [(640, 590)]),
             ("scent", "left", 3.4, dict(sound="HighWind")), ("up", "right", 3.6), ("map", "up", 2.2), ("land", "ink", 2.6, dict(sound="Travel"))),
    ],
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
