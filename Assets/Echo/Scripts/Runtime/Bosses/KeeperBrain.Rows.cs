using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// Attacks in a row (N351): the next one follows after a beat, and only after the last one he rests, the longer the longer the row was. A
    /// swing with its way back, the dance and the four strokes of the lantern are one attack each. The great echo's second half does most
    /// things twice: there each time is one of the row, as long as there is room in it. Whatever the players have to answer in a way of
    /// its own comes alone or last, and so does what a test has asked for (<see cref="Wanted"/>).
    /// </summary>
    public sealed partial class KeeperBrain
    {
        System.Random _rowDice;

        /// <summary>How many attacks he strings together. If nobody has set it, each stands alone, and against two he often turns on the other one.</summary>
        public BossChain Chain { get; } = new BossChain();

        /// <summary>The difficulty says how long his rows are: he doesn't turn on the other one on top of that.</summary>
        bool HasRows => Chain.Beat > 0f;

        /// <summary>The beat between two attacks of a row, or his rest after one: nothing hurries him then.</summary>
        bool TakesHisTime => _pause > 0f && (Chain.IsRunning || Chain.OpenShare > 1f);

        /// <summary>The light, the lamps, his hands, the chain between them or across the hall, the arcs, the lantern in the floor, everything that comes when it calls, and the way out.</summary>
        static bool EndsARow(KeeperAct act) => act == KeeperAct.Shut || act == KeeperAct.Bind || act == KeeperAct.Rake || act == KeeperAct.BeamStart || act == KeeperAct.LightLamp || act == KeeperAct.Grasp
            || act == KeeperAct.Stamp || act == KeeperAct.Mirror || act == KeeperAct.Call || act == KeeperAct.Away;

        /// <summary>The weight of something that can only end a row: none while more are to come after it.</summary>
        float Last(float weight) => Chain.IsRunning && Chain.Begun + 1 < Chain.Length ? 0f : weight;

        /// <summary>The weight of something the great echo does twice in its second half: none if there is only room for one more before a row is as long as any.</summary>
        float Twice(float weight) => IsLast && Chain.IsRunning && Chain.Begun >= BossChain.Longest - 1 ? 0f : weight;

        /// <summary>In a row he only takes what he can be near enough for in time.</summary>
        /// <param name="far">So far off they are, and so near he has to be (m).</param>
        bool Gets(float far, float near, float speed) => !Chain.IsRunning || far - near < speed * _config.RowWaits * 0.8f;

        void Counts(KeeperAct act)
        {
            if (act == KeeperAct.SwingBack)
            {
                return;
            }

            if (act == KeeperAct.Hop)
            {
                // The chain has come across him: he has to step over it, and that was it.
                Chain.End();
                return;
            }

            bool twice = IsLast && (act == KeeperAct.Palm || act == KeeperAct.Stomp || act == KeeperAct.Leap);
            Chain.Attack((float)_rowDice.NextDouble());
            if (twice && Chain.GoesOn)
            {
                // That is the same one twice already.
                Chain.Attack(0f);
                _inARow = 2;
            }

            if (EndsARow(act) || Wanted != null)
            {
                Chain.End();
            }
        }

        /// <summary>An attack is over: on to the next one of its row, or he rests.</summary>
        /// <param name="more">On top of his usual pause (s).</param>
        /// <param name="after">So long he has already taken to recover from it (s): the longer the row, the longer that would have to be.</param>
        void Rests(float more = 0f, float after = 0f, bool turns = false)
        {
            if (Chain.GoesOn)
            {
                GoesOn();
                return;
            }

            Stalk(more, turns);
            _pause = _pause * Chain.OpenShare + after * (Chain.OpenShare - 1f);
        }

        /// <summary>He turns to whoever is next and is at them already.</summary>
        void GoesOn()
        {
            int before = TargetId;
            bool called = _cutter >= 0 || _helper >= 0 || ClosestToALamp() >= 0;
            ChooseTarget();
            if (Pair && !called && Wanted == null && Roll() < _config.TurnsOnOther)
            {
                TargetId = OtherThan(before).Id;
            }

            if (Pair && _self != null && !_self.Struck && TargetId == _self.TargetId)
            {
                // His echo is at that one already: he comes from the other side.
                TargetId = OtherThan(_self.TargetId).Id;
            }

            _pause = Chain.Beat;
            _weary = _chase = 0f;
            _follows = false;
            _plan = _planned = null;
            Do(KeeperAct.Stalk);
            if (Part == KeeperPart.Crown && TryFind(TargetId, out BossTarget target))
            {
                _next = Wanted ?? PickInTheAir((Flat(target) - Position).magnitude) ?? KeeperAct.Flail;
            }
        }

        /// <summary>Whoever he was after has got away from him: he lets the rest of the row be.</summary>
        bool RowIsLost()
        {
            if (!Chain.IsRunning || Time <= Chain.Beat + _config.RowWaits)
            {
                return false;
            }

            Chain.End();
            Rests();
            return true;
        }
    }
}
