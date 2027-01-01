using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// Three and four of them. Each is gone for in turn, what is meant for two is there for all who stand, and what they have to strike out takes
    /// about as many blows of each as with two. Only who is really there and on their feet counts, never the difficulty; with one or two
    /// nothing here changes anything.
    /// </summary>
    public sealed partial class KeeperBrain
    {
        readonly BossPatience _temper = new BossPatience();

        /// <summary>How long it is since each had their turn (s): whatever has caught them meanwhile was meant for all of them, or for somebody else.</summary>
        readonly Dictionary<int, float> _waits = new Dictionary<int, float>();

        /// <summary>Those for whom one of a beaten boss's echoes has already come in this call.</summary>
        readonly HashSet<int> _calledFor = new HashSet<int>();

        /// <summary>Somebody who stands over one who is down, among three or four, or -1.</summary>
        int _helper = -1;

        /// <summary>So many more than two are on their feet.</summary>
        int Beyond => Mathf.Max(0, _standing.Count - 2);

        /// <summary>One of several is down, and still two or more stand.</summary>
        bool SomeStand => _standing.Count > 1 && _standing.Count < _players.Count;

        bool Stands(int id) => _standing.Exists(one => one.Id == id);

        // ---- Whose turn it is -----------------------------------------------------------------------------------------------

        /// <summary>
        /// Whoever he has left alone this long comes before anything else (s). With more of them each waits longer for their turn: that alone
        /// must not keep him from everything that is meant for all of them.
        /// </summary>
        float LeavesAlone => _config.LeaveAlone * (1f + _config.WaitsMore * Beyond);

        /// <summary>He only takes his time for the lighthouse if none of them has been left alone longer than this (s).</summary>
        float LeavesForTheLight => 4f * (1f + _config.WaitsMore * Beyond);

        /// <summary>How long this one has waited for their turn (s).</summary>
        float WaitsFor(int id) => _waits.TryGetValue(id, out float time) ? time : 0f;

        /// <summary>With three or four somebody always waits. Whoever he goes for isn't left alone, whether it catches them or not.</summary>
        void IsNotLeftAlone(int id)
        {
            if (Beyond > 0)
            {
                _alone[id] = 0f;
            }
        }

        /// <summary>He goes for this one, and for the others first from now on.</summary>
        void HadTheirTurn(int id)
        {
            IsNotLeftAlone(id);
            _waits[id] = 0f;
        }

        void TakesTurns(KeeperAct act)
        {
            if (act == KeeperAct.Hop)
            {
                // He only steps over his chain.
                return;
            }

            if (act != KeeperAct.BeamStart && act != KeeperAct.Grasp && act != KeeperAct.Bind && act != KeeperAct.Mirror)
            {
                HadTheirTurn(TargetId);
                return;
            }

            // That is for all of them. Whoever was next still is.
            foreach (BossTarget player in _standing)
            {
                IsNotLeftAlone(player.Id);
            }
        }

        /// <summary>The other one of two; of more than two whoever of the others has waited longest for their turn.</summary>
        /// <param name="but">None of these, as long as there is somebody else.</param>
        BossTarget OtherThan(int player, HashSet<int> but = null)
        {
            if (Beyond == 0)
            {
                return _standing[0].Id == player ? _standing[1] : _standing[0];
            }

            BossTarget other = _standing[0];
            float longest = float.MinValue;
            foreach (BossTarget one in _standing)
            {
                float waits = WaitsFor(one.Id) - (but != null && but.Contains(one.Id) ? 10000f : 0f);
                if (one.Id != player && waits > longest)
                {
                    longest = waits;
                    other = one;
                }
            }

            return other;
        }

        // ---- As many as there are hands -------------------------------------------------------------------------------------

        /// <summary>So many flames burn where so many burn for two.</summary>
        int ForAll(int flames) => Mathf.RoundToInt(flames * (1f + _config.MoreFlames * Beyond));

        /// <summary>So much longer he is open if only some of them have held what came for each (s): nothing for the first one, and more with each.</summary>
        /// <param name="least">For one of them, and for all (s).</param>
        static float ForSome(int held, int of, float least, float most) => Mathf.Lerp(0f, most - least, (held - 1f) / Mathf.Max(1, of - 1));

        // ---- Where he looks -------------------------------------------------------------------------------------------------

        /// <summary>Before most of them: the middle of four may well be where he stands himself.</summary>
        Vector2 BeforeMost(float half)
        {
            Vector2 best = Between();
            float most = float.MinValue;
            for (int i = 0; Beyond > 0 && i < _standing.Count; i++)
            {
                float way = HeadingOf(Flat(_standing[i]) - Position), worth = -Mathf.Abs(Mathf.DeltaAngle(Heading, way)) / 360f;
                foreach (BossTarget player in _standing)
                {
                    worth += Mathf.Abs(Mathf.DeltaAngle(way, HeadingOf(Flat(player) - Position))) <= half ? 1f : 0f;
                }

                if (worth > most)
                {
                    most = worth;
                    best = Flat(_standing[i]);
                }
            }

            return best;
        }

        /// <summary>The way from the middle (degrees) on which two beams light up furthest from each of them.</summary>
        float BesideAll()
        {
            float best = 0f, most = float.MinValue;
            for (float way = 0f; way < 180f; way += 10f)
            {
                float least = 90f;
                foreach (BossTarget player in _standing)
                {
                    float off = Mathf.Abs(Mathf.DeltaAngle(way, HeadingOf(Flat(player))));
                    least = Mathf.Min(least, Mathf.Min(off, 180f - off));
                }

                if (least > most)
                {
                    most = least;
                    best = way;
                }
            }

            return best;
        }

        // ---- Hooks and chains for all of them -------------------------------------------------------------------------------

        /// <summary>A hook gets to them from there: neither too far off nor too near.</summary>
        bool Hookable(in BossTarget player, Vector2 from)
        {
            float far = (Flat(player) - from).magnitude;
            return far <= _config.Both.Reach - 0.4f && far >= 1.2f * Size;
        }

        /// <summary>So many he has to reach before he throws: all of two; of more all but one, and after a while it is enough if he gets two.</summary>
        int HooksFor => Beyond == 0 ? _standing.Count : _pause > -1f ? _standing.Count - 1 : 2;

        /// <summary>
        /// Two hooks for three or four: first at the two he has left alone longest, and as soon as he has them back once more, at the others. So
        /// each of them has one to hold.
        /// </summary>
        void ThrowAt(List<BossTarget> near)
        {
            _throwsAgain = near.Count > 2 ? KeeperMoves.BothLands + _config.BothAgain : 0f;
            for (int i = 0; i < near.Count && i < _hooks.Length; i++)
            {
                _hooks[i] = new Hook { Id = near[i].Id, Meant = near[i].Id, Aim = Flat(near[i]), LandsAt = i < 2 ? KeeperMoves.BothLands : _throwsAgain };
                HadTheirTurn(near[i].Id);
            }

            // The right hook for whoever stands further right, or on his right side if there is only one more.
            for (int i = 0; i < near.Count; i += 2)
            {
                bool alone = i + 1 >= near.Count;
                float right = Vector2.Dot(_hooks[i].Aim - Position, Right);
                if (right < (alone ? 0f : Vector2.Dot(_hooks[i + 1].Aim - Position, Right)))
                {
                    (_hooks[i], _hooks[i + 1]) = (_hooks[i + 1], _hooks[i]);
                }
            }
        }

        /// <summary>
        /// Four hang on two chains, two by two. Of three two hang together, and the third on their own echo, as somebody alone does; never the same
        /// one twice running. Always those who stand nearest to each other.
        /// </summary>
        void TieAll()
        {
            float Far(int a, int b) => (Flat(_standing[a]) - Flat(_standing[b])).magnitude;
            int best = -1;
            float least = float.MaxValue;
            if (_standing.Count == 3)
            {
                for (int one = 0; one < 3; one++)
                {
                    float far = Far((one + 1) % 3, (one + 2) % 3);
                    if (_standing[one].Id != _onTheirOwn && far < least)
                    {
                        least = far;
                        best = one;
                    }
                }

                _onTheirOwn = _standing[best].Id;
                _ties.Add(new KeeperTie(_standing[(best + 1) % 3].Id, _standing[(best + 2) % 3].Id));
                _ties.Add(new KeeperTie(_onTheirOwn, -1));
                return;
            }

            for (int with = 1; with < 4; with++)
            {
                float far = Mathf.Max(Far(0, with), Far(with % 3 + 1, (with + 1) % 3 + 1));
                if (far < least)
                {
                    least = far;
                    best = with;
                }
            }

            _ties.Add(new KeeperTie(_standing[0].Id, _standing[best].Id));
            _ties.Add(new KeeperTie(_standing[best % 3 + 1].Id, _standing[(best + 1) % 3 + 1].Id));
        }
    }
}
