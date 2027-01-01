using System;
using System.Collections.Generic;

namespace Echo.World
{
    /// <summary>The new gear's way from its mould to the hoist's drive, engine-free: it rolls, and waits at each stop until that is clear.</summary>
    public sealed class GearRun
    {
        readonly float _length;
        readonly float _speed;
        readonly float[] _stops;
        readonly int _presses;
        readonly float _under;

        /// <param name="stops">How far along the way it stops (m), in order.</param>
        /// <param name="presses">Beyond each of the first so many stops a press comes down.</param>
        /// <param name="under">So far after such a stop it is out from under the press (m).</param>
        public GearRun(float length, float speed, IReadOnlyList<float> stops, int presses = 0, float under = 0f)
        {
            _length = length;
            _speed = speed;
            _presses = presses;
            _under = under;
            _stops = new float[stops.Count];
            for (int i = 0; i < stops.Count; i++)
            {
                _stops[i] = stops[i];
            }
        }

        /// <summary>How far it has come (m).</summary>
        public float Distance { get; private set; }

        /// <summary>How many stops are behind it.</summary>
        public int Passed { get; private set; }

        /// <summary>It stands at the next stop.</summary>
        public bool IsAtStop { get; private set; }
        public bool IsDone => Distance >= _length;

        /// <summary>It has left a stop before a press, and that may still come down on it: here it waits for nobody.</summary>
        bool IsUnderPress => !IsAtStop && Passed > 0 && Passed <= _presses && Distance < _stops[Passed - 1] + _under;

        /// <param name="followed">Somebody is near enough; if not it waits for them, but never under a press.</param>
        /// <param name="isClear">Whether it may go on from a stop.</param>
        /// <returns>How far it rolled (m).</returns>
        public float Tick(float deltaTime, bool followed, Func<int, bool> isClear)
        {
            // Before a press it goes only with them: by the time they come that may be down again.
            if (IsAtStop && (followed || Passed >= _presses) && isClear(Passed))
            {
                IsAtStop = false;
                Passed++;
            }

            if (IsDone || IsAtStop || !followed && !IsUnderPress)
            {
                return 0f;
            }

            float before = Distance;
            float limit = Passed < _stops.Length ? _stops[Passed] : _length;
            Distance = Math.Min(Distance + _speed * deltaTime, limit);
            IsAtStop = Passed < _stops.Length && Distance >= limit;
            return Distance - before;
        }
    }
}
