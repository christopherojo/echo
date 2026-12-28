using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// One figure after another without the rest between (N351). A row belongs to both of them: figures follow each other, and never two at
    /// once. Whoever misses with the last blow of a figure runs on to the next one and isn't open; the longer the row was, the longer they are
    /// after it. A hunt is a row of blows already and comes only once in one. The ring and the tug want an answer from the party and
    /// only end one, and in the turned light the one that is solid hunts without any. Whoever throws one of them back ends it.
    /// </summary>
    public sealed partial class HoundsBrain
    {
        readonly System.Random _dice;

        /// <summary>Their order as it is now: what didn't fit into a row has changed places with what came instead.</summary>
        readonly HoundsFigure[] _order = new HoundsFigure[Order.Length];

        /// <summary>So many figures the row has had by now, or the last one had; whether a hunt was among them, and what came last.</summary>
        int _row;
        bool _huntDone;
        HoundsFigure _did;

        /// <summary>How many figures they string together before they rest.</summary>
        public BossChain Chain { get; } = new BossChain();

        /// <summary>Only a hunt goes on after a blow that has left one of them open. A spring at whoever comes too near while they rest belongs to no row.</summary>
        bool IsLastBlow => Figure != HoundsFigure.Prowl && (Figure != HoundsFigure.Hunt || _blows >= _most);

        /// <summary>The next figure follows at once.</summary>
        bool RowGoesOn => Chain.GoesOn && IsLastBlow;

        /// <summary>After a row one is open for so many times as long as usual, and takes so much more before it springs away.</summary>
        public float Longer => _row > 1 && !Chain.GoesOn && IsLastBlow ? Chain.OpenShare : 1f;

        void StartRows()
        {
            Chain.End();
            Order.CopyTo(_order, 0);
            _row = 0;
            _huntDone = false;
            _did = HoundsFigure.Away;
        }

        /// <summary>A figure begins: the next of their row, or the first of a new one.</summary>
        void CountTheRow()
        {
            bool goesOn = Chain.IsRunning;
            _row = goesOn ? _row + 1 : 1;
            _huntDone &= goesOn;
            Chain.Attack((float)_dice.NextDouble());
            if (Wanted.HasValue || Light != HoundLight.Both)
            {
                Chain.End();
            }
        }

        /// <summary>The next of their order that fits; what doesn't yet comes as soon as it does.</summary>
        HoundsFigure NextInOrder()
        {
            int next = _next++ % _order.Length, takes = next;
            for (int i = 1; i < _order.Length && !Fits(_order[takes]); i++)
            {
                takes = (next + i) % _order.Length;
            }

            (_order[next], _order[takes]) = (_order[takes], _order[next]);
            _did = _order[next];
            _huntDone |= _did == HoundsFigure.Hunt;
            return _did;
        }

        bool Fits(HoundsFigure figure) => figure != _did && figure switch
        {
            HoundsFigure.Hunt => !_huntDone,
            HoundsFigure.Herd => !Chain.GoesOn,
            HoundsFigure.Tug => !Chain.GoesOn,
            _ => true,
        };

        /// <summary>What begins now may be the end of their row, or have nothing to do with it.</summary>
        void MindTheRow(HoundsFigure figure)
        {
            switch (figure)
            {
                case HoundsFigure.Herd:
                case HoundsFigure.Tug:
                    Chain.End();
                    break;
                case HoundsFigure.Howl:
                case HoundsFigure.Bait:
                case HoundsFigure.Watch:
                case HoundsFigure.Won:
                    Chain.End();
                    _row = 0;
                    break;
            }
        }

        /// <summary>
        /// Their row isn't over: as soon as both are on their feet the next figure begins, for the other player if there is one. They run to
        /// their places for it and stare, as always.
        /// </summary>
        void GoOn(float dt)
        {
            foreach (Hound dog in _dogs)
            {
                if (dog.Act == HoundAct.Flat)
                {
                    dog.Do(HoundAct.GetUp);
                }
                else if (dog.IsFree)
                {
                    Circle(dog, dt, nips: false);
                }
            }

            if (BothFree && FigureTime >= Chain.Beat)
            {
                Next();
            }
            else if (FigureTime > 4f)
            {
                // One of them doesn't get back to its feet: they rest after all.
                Chain.End();
            }
        }
    }
}
