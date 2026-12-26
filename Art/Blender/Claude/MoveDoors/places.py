"""
The four doors: where they stand, how far they reach, and how their pieces move. build.py writes all of it to FBX/doors.json, which
Unity's MoveDoorBuilder reads, so this is the only place that has it.

at, yaw   the middle on the ground, and the way through (degrees; 0 is north, 90 east)
gap       half the width that comes free                 side   how far the solid sides reach from the middle, west and east
hit       where a blow counts: from, to (x, y, z)        rest, stays   models that come when it opens, that never change
blocks    boxes nobody walks through until it is open, besides the one across the gap: from, to
pieces    model, then how a wrong blow swings it and where the right one takes it: metres and degrees about x, y, z, in its own axes
          after, time: seconds; falls: it gathers speed like something let go; gone: nothing of it is seen afterwards
"""


def piece(model, nudge=(0, 0, 0), nudge_turn=(0, 0, 0), to=(0, 0, 0), turn=(0, 0, 0), after=0., time=.5, falls=False, gone=False):
    return dict(model=model, nudgeMove=nudge, nudgeTurn=nudge_turn, openMove=to, openTurn=turn, after=after, time=time, falls=falls, gone=gone)


DOORS = {
    # The war front, on the walk over the downs.
    "Board": dict(at=(-5.4, 4.86, 103.4), yaw=39., gap=1.9, side=(5.9, 6.2), hit=((-1.9, .1, -.8), (1.9, 3.3, .4)), rest="BoardRest", stays=["BoardSide"], pieces=[
        piece("Board", nudge_turn=(2.6, 0, 0), to=(0, -.02, 0), turn=(76., 0, 0), time=.62, falls=True),
        piece("BoardRope", nudge_turn=(0, 0, 9), time=.05, gone=True),
    ]),
    # The salt pans, at the head of the first stair.
    "Wedge": dict(at=(5.4, 6., 2.4), yaw=46., gap=2.2, side=(2.9, 3.1), hit=((-2.1, .1, -.85), (2.1, 2.2, .4)), rest="WedgeRest", stays=["WedgeSide"], pieces=[
        piece("Wedge", nudge=(0, -.07, 0), to=(0, -2.1, .1), time=.16),
        piece("WedgeLeft", nudge_turn=(0, 0, 1.2), to=(-.7, -2.6, 0), turn=(0, 0, 52), after=.1, time=.6, falls=True, gone=True),
        piece("WedgeRight", nudge_turn=(0, 0, -1.2), to=(.7, -2.6, 0), turn=(0, 0, -52), after=.1, time=.6, falls=True, gone=True),
    ]),
    # The Greenwood, before the first lookout.
    "Withies": dict(at=(-13.3, 6.85, -13.2), yaw=29., gap=2.0, side=(3.6, 3.6), hit=((-2, .1, -.6), (2, 2.2, .5)), rest="WithiesRest", stays=["WithiesSide"], pieces=[
        piece("WithiesLeft", nudge_turn=(0, -15, 0), to=(-.15, -.1, .1), turn=(0, -82, 24), time=.42),
        piece("WithiesRight", nudge_turn=(0, 15, 0), to=(.15, -.1, .1), turn=(0, 82, -24), time=.42),
    ]),
    # The Highmarch, at the foot of the ramp.
    "Log": dict(at=(6.3, .4, 10.05), yaw=48., gap=2.0, side=(4.0, 4.0), hit=((-1.9, .1, -1.8), (1.9, 2.2, .4)), blocks=[(-.3, -.5, -1.75, .3, 1.4, -.4)], rest="LogRest", stays=["LogSide"], pieces=[
        piece("Log", nudge=(0, 0, .17), to=(0, -.15, 3.4), time=.3, gone=True),
        piece("LogStand", to=(0, -1.3, 0), turn=(40, 0, 0), after=.05, time=.35, falls=True, gone=True),
        piece("LogLeft", nudge=(0, 0, .04), to=(-.9, -2.2, .7), turn=(12, 0, 34), after=.1, time=.55, falls=True, gone=True),
        piece("LogRight", nudge=(0, 0, .04), to=(.9, -2.2, .7), turn=(12, 0, -34), after=.1, time=.55, falls=True, gone=True),
    ]),
}
