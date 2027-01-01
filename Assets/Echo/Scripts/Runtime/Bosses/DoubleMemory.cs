using System;
using System.Collections.Generic;
using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>How well the double knows a blow.</summary>
    public enum BlowRead
    {
        /// <summary>You hardly ever do this: it goes in deep and breaks a piece out.</summary>
        Unknown,
        Ordinary,

        /// <summary>Its sword is already there.</summary>
        Known,
    }

    /// <summary>
    /// What the double knows about the players' blows, engine-free: a list for each of them, taken from the <see cref="MoveLedger"/>, that
    /// goes on learning in the fight. A new trick is an old one after eight or ten blows, and the same thing over and over is nothing.
    /// </summary>
    public sealed class DoubleMemory
    {
        /// <summary>The cuts of a combo that come within this time (s) of each other are one combo.</summary>
        const float ComboGap = 1.3f;

        readonly DoubleConfig _config;
        readonly float[][] _past;
        readonly float[][] _weights;
        readonly GuardMove[] _last;
        readonly int[] _row;
        readonly float[] _lastLight;
        readonly List<GuardMove>[] _struck;

        /// <param name="shares">For each player the shares of the <see cref="MoveLedger"/>.</param>
        public DoubleMemory(DoubleConfig config, float[][] shares)
        {
            _config = config;
            _past = Array.ConvertAll(shares, OfBlows);
            _weights = new float[shares.Length][];
            _last = new GuardMove[shares.Length];
            _row = new int[shares.Length];
            _lastLight = new float[shares.Length];
            _struck = Array.ConvertAll(shares, _ => new List<GuardMove>());
            Reset();
        }

        /// <summary>Forgets what it saw in this fight.</summary>
        public void Reset()
        {
            for (int player = 0; player < _past.Length; player++)
            {
                _weights[player] = Array.ConvertAll(_past[player], share => share * _config.PastWeight);
                _row[player] = 0;
                _lastLight[player] = float.NegativeInfinity;
                _struck[player].Clear();
            }
        }

        /// <summary>The shares of the attacks alone; together they are 1.</summary>
        public static float[] OfBlows(float[] shares)
        {
            float sum = 0f;
            for (int i = 0; i < MoveLedger.Attacks; i++)
            {
                sum += shares[i];
            }

            var blows = new float[MoveLedger.Attacks];
            for (int i = 0; i < blows.Length; i++)
            {
                // Somebody who only ever parried has shown no blow at all; then none is more likely than another.
                blows[i] = sum > 0f ? shares[i] / sum : 1f / blows.Length;
            }

            return blows;
        }

        /// <summary>The share of this move in a player's blows, as it sees it now.</summary>
        public float Share(int player, GuardMove move)
        {
            float sum = 0f;
            foreach (float weight in _weights[player])
            {
                sum += weight;
            }

            return _weights[player][(int)move] / sum;
        }

        /// <summary>The last blows this player struck it with in this fight, in their order. The same one again and again is there once.</summary>
        public IReadOnlyList<GuardMove> LastBlows(int player) => _struck[player];

        /// <summary>How often a player has done the same thing in a row.</summary>
        public int InARow(int player, GuardMove move) => _row[player] > 0 && _last[player] == move ? _row[player] : 0;

        public BlowRead Read(int player, GuardMove move)
        {
            float share = Share(player, move);
            return share > _config.KnownFrom || InARow(player, move) > 2 ? BlowRead.Known : share < _config.UnknownBelow ? BlowRead.Unknown : BlowRead.Ordinary;
        }

        /// <summary>The share of its damage that a blow does. Ask before <see cref="Learn"/> or after: it is about the blow that was learnt last.</summary>
        public float Through(int player, GuardMove move)
        {
            float share = Share(player, move);
            float through = share < _config.UnknownBelow ? _config.UnknownThrough : share <= _config.KnownFrom ? 1f
                : Mathf.Lerp(_config.KnownThrough, _config.StaleThrough, Mathf.InverseLerp(_config.KnownFrom, _config.StaleFrom, share));
            int before = Mathf.Max(0, InARow(player, move) - 1);
            return through * _config.InARow[Mathf.Min(before, _config.InARow.Length - 1)];
        }

        /// <summary>A blow reached it, whether it did anything or not. The cuts of one combo are one blow.</summary>
        /// <returns>True if it was a new one, and no further cut of the same combo.</returns>
        public bool Learn(int player, GuardMove move, int step, float now)
        {
            if (move == GuardMove.LightCombo)
            {
                bool goesOn = step > 0 && now - _lastLight[player] < ComboGap;
                _lastLight[player] = now;
                if (goesOn)
                {
                    return false;
                }
            }

            _row[player] = _last[player] == move ? _row[player] + 1 : 1;
            _last[player] = move;
            Note(_struck[player], move);
            _weights[player][(int)move] += _config.LearnWeight;
            return true;
        }

        void Note(List<GuardMove> struck, GuardMove move)
        {
            if (struck.Count > 0 && struck[struck.Count - 1] == move)
            {
                return;
            }

            struck.Add(move);
            if (struck.Count > _config.QuoteMost)
            {
                struck.RemoveAt(0);
            }
        }
    }
}
