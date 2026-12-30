"""
The pages of the end: where their panels lie, how they come and how long they play. What is in them: endings.py, and docs/design/story-boards-2.md.

    LastChoice   before the choice
    EndHoldOn    the throne: one king, and a friend who comes back and back
    EndLetGo     the crown in the earth: it goes dark
    EndForest    and what was under it
    EndStone     nobody decided: they argued until they were stone
    EndTown      and what grew round them
"""
from boards import LOW, page, rows, TOP

# A picture in the dark: its panel lies over the whole page and, as the page stands a little smaller and higher on the screen, over its rim as well.
ALL = [(-200, -130), (2120, -130), (2120, 1290), (-200, 1290)]
WINDOW = [(680, 352), (1240, 352), (1240, 700), (680, 700)]
FOUR = [(482, 482), (960, 960), (1438, 1438)]

ENDINGS = {
    "LastChoice": [
        page(rows([TOP, LOW], [(1015, 905)]), ("keep", "left", 5., dict(sound="Reform")), ("give", "right", 5., dict(sound="HighWind"))),
    ],
    "EndHoldOn": [
        page(rows([TOP, LOW], []), ("king", "fade", 6.5, dict(sound="Reform"))),
        page(rows([TOP, (497, 497), LOW], [(1262, 1206)], FOUR),
             ("returns", "left", 4., dict(sound="WakingGather")), ("chip", "cut", 2.4, dict(sound="ShieldCrack")),
             ("boy", "up", 1.8), ("man", "up", 1.8), ("old", "up", 2.4), ("empty", "fade", 3.2, dict(sound="HighWind"))),
        page([*rows([TOP, (610, 610)], [(1130, 1190)]), [(34, 628), (1886, 628), (1886, 899), (34, 899)], [(34, 913), (1886, 913), (1886, 1047), (34, 1047)]],
             ("asks", "fade", 3.6, dict(asks=True, sound="KeeperTell")), ("again", "cut", 2.8, dict(sound="WakingGather")),
             ("lives", "fade", 5.2, dict(ink=0., rest=1., sound="ShieldCrack")), ("faster", "fade", 3.2, dict(ink=0., rest=1., sound="Chain"))),
        page([rows([TOP, LOW], [])[0], ALL, WINDOW, WINDOW], ("bursts", "cut", 6., dict(shake=.9, sound="ShellShatter")), ("night", "fade", 1.6, dict(ink=0., big=64)),
             ("stone", "fade", 4.2, dict(ink=.004, sound="HighWind")), ("eyes", "fade", 7., dict(ink=.004, sound="WakingGather"))),
    ],
    "EndLetGo": [
        page(rows([TOP, (612, 580), LOW], [], [(690, 640)]),
             ("laid", "fade", 4.6, dict(sound="Refuge")), ("stirs", "cut", 2.4, dict(sound="WoodLash")), ("rises", "right", 4., dict(shake=.4, sound="RootTear"))),
        page([*rows([TOP, (470, 500), LOW], [(930, 990)], []), ALL],
             ("fields", "left", 3., dict(sound="WoodLash")), ("city", "right", 3., dict(sound="RootTear")), ("land", "fade", 4.4, dict(sound="Chain")), ("black", "fade", 7., dict(ink=0.))),
    ],
    "EndForest": [
        page([ALL, rows([TOP, LOW], [])[0]], ("shoot", "fade", 4.6, dict(ink=0.)), ("seed", "fade", 7.5, dict(sound="Refuge", rest=1.36, big=2560))),
        page(rows([TOP, (462, 440), LOW], [(960, 960)], []), ("grown", "left", 3.8), ("land", "right", 3.8, dict(sound="WakingGather")), ("rest", "fade", 9., dict(sound="Refuge"))),
    ],
    "EndStone": [
        page(rows([TOP, (540, 540), LOW], [(960, 960)], [(960, 960)]),
             ("summer", "fade", 4.2, dict(sound="KeeperTell")), ("autumn", "cut", 2.4, dict(sound="HighWind")), ("winter", "cut", 2.4, dict(sound="HighWind")), ("spring", "cut", 3.6)),
        page([*rows([TOP, (500, 476), LOW], [(985, 935)], [(1050, 1100)]), ALL],
             ("web", "fade", 3.6), ("agree", "cut", 3.4, dict(sound="WakingGather")), ("cant", "fade", 4.6, dict(sound="ShieldCrack")), ("closes", "fade", 4., dict(sound="RootTear")), ("black", "fade", 5., dict(ink=0., big=64))),
    ],
    "EndTown": [
        page(rows([TOP, (540, 540), LOW], [(960, 960)], [(960, 960)]), ("land", "fade", 4.2, dict(sound="Refuge")), ("still", "fade", 3.6), ("tent", "cut", 3.8), ("huts", "cut", 3.6)),
        page([rows([TOP, LOW], [])[0], [(1406, 58), (1862, 58), (1862, 366), (1406, 366)]], ("square", "fade", 8., dict(sound="WakingGather")), ("nest", "up", 6.)),
    ],
}
