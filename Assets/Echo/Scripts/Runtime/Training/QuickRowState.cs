using System;
using Echo.Session;
using UnityEngine;

namespace Echo.Training
{
    public enum RowAnswer
    {
        /// <summary>Not the one that is next.</summary>
        Nothing,

        /// <summary>The last one, but not out of a roll.</summary>
        Wrong,
        Right,

        /// <summary>That was the last one.</summary>
        Done,
    }

    /// <summary>
    /// A row of targets to be struck one after the other, each sooner than the one before. Everybody has their own way along it. The
    /// last one takes only a blow out of a roll, and its time is so short that nothing else gets there anyway.
    /// </summary>
    public sealed class QuickRowState
    {
        sealed class Runner
        {
            public int Next;
            public float Left;
            public float Rest;
        }

        readonly float[] _windows;
        readonly float _rest;
        readonly Runner[] _runners = new Runner[PlayerDeviceRoster.MaxPlayers];

        /// <param name="windows">From each target to the next (s): one fewer than there are targets.</param>
        public QuickRowState(float[] windows, float rest)
        {
            _windows = windows != null && windows.Length > 0 ? windows : throw new ArgumentException("A row has at least two targets.", nameof(windows));
            _rest = Mathf.Max(0f, rest);
            for (int i = 0; i < _runners.Length; i++)
            {
                _runners[i] = new Runner();
            }
        }

        public int Count => _windows.Length + 1;

        /// <summary>Which one this player has to strike next; -1 while the row rests for them.</summary>
        public int Next(int player) => Knows(player) && _runners[player].Rest <= 0f ? _runners[player].Next : -1;

        /// <summary>Of the time for the next one, 1 to 0; 0 before they have begun.</summary>
        public float Left(int player) => Knows(player) && _runners[player].Next > 0 ? Mathf.Clamp01(_runners[player].Left / _windows[_runners[player].Next - 1]) : 0f;

        public RowAnswer Strike(int player, int target, bool outOfRoll)
        {
            if (!Knows(player) || _runners[player].Rest > 0f)
            {
                return RowAnswer.Nothing;
            }

            Runner runner = _runners[player];
            // The first one starts it afresh at any time.
            if (target == 0)
            {
                Step(runner, 1);
                return RowAnswer.Right;
            }

            if (target != runner.Next)
            {
                return RowAnswer.Nothing;
            }

            if (target < _windows.Length)
            {
                Step(runner, target + 1);
                return RowAnswer.Right;
            }

            if (!outOfRoll)
            {
                return RowAnswer.Wrong;
            }

            runner.Next = 0;
            runner.Rest = _rest;
            return RowAnswer.Done;
        }

        /// <returns>True when this player's time ran out on this step.</returns>
        public bool Tick(int player, float deltaTime)
        {
            if (!Knows(player))
            {
                return false;
            }

            Runner runner = _runners[player];
            runner.Rest = Mathf.Max(0f, runner.Rest - deltaTime);
            if (runner.Next == 0)
            {
                return false;
            }

            runner.Left -= deltaTime;
            if (runner.Left > 0f)
            {
                return false;
            }

            runner.Next = 0;
            return true;
        }

        void Step(Runner runner, int next)
        {
            runner.Next = next;
            runner.Left = _windows[next - 1];
        }

        static bool Knows(int player) => player >= 0 && player < PlayerDeviceRoster.MaxPlayers;
    }
}
