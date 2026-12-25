using System;
using System.Collections.Generic;
using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>How an attack comes, if it is the only one somebody ever does.</summary>
    public enum DoubleRhythm
    {
        Plain,

        /// <summary>Held half as long again.</summary>
        Held,

        /// <summary>Once, and again from the other side.</summary>
        Twice,
    }

    /// <summary>
    /// The moves the double has from one player, engine-free: their three most used attacks and most used habit, and for the last part the
    /// attack they use least. Picks by share, but no attack more than the most of one, and none three times running. Of somebody who knows
    /// only one move it is that one in three rhythms, and the rest from the guard's school.
    /// </summary>
    public sealed class DoubleHand
    {
        const int Size = 3;
        static readonly GuardMove[] School = { GuardMove.LightCombo, GuardMove.Heavy, GuardMove.DashSlash };

        readonly DoubleConfig _config;
        readonly System.Random _random;
        readonly List<GuardMove> _attacks = new List<GuardMove>();
        readonly float[] _shares;
        GuardMove _last;
        int _row;
        DoubleRhythm _rhythm;

        /// <param name="shares">The shares of the <see cref="MoveLedger"/>.</param>
        public DoubleHand(DoubleConfig config, float[] shares, System.Random random)
        {
            _config = config;
            _random = random;
            float[] blows = DoubleMemory.OfBlows(shares);
            var byShare = new List<GuardMove>();
            for (int i = 0; i < MoveLedger.Attacks; i++)
            {
                byShare.Add((GuardMove)i);
            }

            // A stable order, so that the same habits always give the same double.
            byShare.Sort((a, b) => blows[(int)b] != blows[(int)a] ? blows[(int)b].CompareTo(blows[(int)a]) : a.CompareTo(b));
            IsOneTrick = blows[(int)byShare[0]] > config.OneTrickFrom;
            _attacks.Add(byShare[0]);
            if (!IsOneTrick)
            {
                for (int i = 1; i < Size && blows[(int)byShare[i]] > 0f; i++)
                {
                    _attacks.Add(byShare[i]);
                }
            }

            foreach (GuardMove move in School)
            {
                if (_attacks.Count < Size && !_attacks.Contains(move))
                {
                    _attacks.Add(move);
                }
            }

            Least = byShare.FindLast(move => !_attacks.Contains(move));
            Habit = GuardMove.Parry;
            for (GuardMove habit = GuardMove.Roll; habit <= GuardMove.Echo; habit++)
            {
                Habit = shares[(int)habit] > shares[(int)Habit] ? habit : Habit;
            }

            _shares = Capped(_attacks.ConvertAll(move => Mathf.Max(blows[(int)move], 0.08f)), config.MostOfOne);
        }

        /// <summary>Most used first.</summary>
        public IReadOnlyList<GuardMove> Attacks => _attacks;
        public GuardMove Habit { get; }

        /// <summary>What this player does least, of all that isn't in the hand.</summary>
        public GuardMove Least { get; }

        /// <summary>They have used nearly only one move: the first of <see cref="Attacks"/>.</summary>
        public bool IsOneTrick { get; }

        /// <summary>How often it picks each of <see cref="Attacks"/>.</summary>
        public IReadOnlyList<float> Shares => _shares;

        /// <summary>Makes them add up to 1, with none above the most; what is cut off goes to the others by their size.</summary>
        static float[] Capped(List<float> shares, float most)
        {
            float sum = 0f;
            shares.ForEach(share => sum += share);
            float[] capped = shares.ConvertAll(share => share / sum).ToArray();
            for (int round = 0; round < capped.Length; round++)
            {
                float over = 0f, free = 0f;
                foreach (float share in capped)
                {
                    over += Mathf.Max(0f, share - most);
                    free += share < most ? share : 0f;
                }

                if (over < 0.0001f || free <= 0f)
                {
                    break;
                }

                for (int i = 0; i < capped.Length; i++)
                {
                    capped[i] = capped[i] >= most ? most : capped[i] + over * capped[i] / free;
                }
            }

            return capped;
        }

        /// <summary>The next attack.</summary>
        /// <param name="least">The last part: also what they do least.</param>
        public GuardMove Pick(bool least, out DoubleRhythm rhythm)
        {
            GuardMove move = least && _random.NextDouble() < _config.LeastShare ? Least : ByShare();
            for (int i = 0; i < 20 && _row >= 2 && move == _last; i++)
            {
                move = ByShare();
            }

            if (_row >= 2 && move == _last)
            {
                move = _attacks.Find(other => other != _last);
            }

            _row = move == _last ? _row + 1 : 1;
            _last = move;

            rhythm = DoubleRhythm.Plain;
            if (IsOneTrick && move == _attacks[0])
            {
                // Plain the first time, and never the same way twice running.
                rhythm = _rhythm;
                _rhythm = (DoubleRhythm)(((int)_rhythm + 1 + _random.Next(2)) % 3);
            }

            return move;
        }

        GuardMove ByShare()
        {
            double at = _random.NextDouble();
            for (int i = 0; i < _shares.Length; i++)
            {
                at -= _shares[i];
                if (at < 0d)
                {
                    return _attacks[i];
                }
            }

            return _attacks[_attacks.Count - 1];
        }
    }
}
