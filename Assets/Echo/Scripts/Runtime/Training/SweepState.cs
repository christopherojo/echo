using Echo.Session;
using UnityEngine;

namespace Echo.Training
{
    public enum SweepMeeting
    {
        None,

        /// <summary>It went by under them.</summary>
        Over,
        Hit,
    }

    /// <summary>
    /// A low beam that goes round and round, with an arm to each side. Each time an arm comes by, a player is met once: it hits
    /// them if they touch the ground at any moment of it, or it passes under them.
    /// </summary>
    public sealed class SweepState
    {
        enum Pass
        {
            Away,
            Above,
            Struck,
        }

        readonly float _reach;
        readonly float _inner;
        readonly float _halfWidth;
        readonly int _arms;
        readonly Pass[] _passes = new Pass[PlayerDeviceRoster.MaxPlayers];
        float _turned;

        /// <param name="reach">From the middle to its tip (m).</param>
        /// <param name="inner">Nobody is hit nearer to the middle than this (m).</param>
        /// <param name="halfWidth">Half as wide as it strikes (m).</param>
        public SweepState(float reach, float inner, float halfWidth, int arms = 2, float from = 0f)
        {
            _reach = reach;
            _inner = inner;
            _halfWidth = Mathf.Max(0.01f, halfWidth);
            _arms = Mathf.Max(1, arms);
            Angle = Mathf.Repeat(from, 360f);
        }

        /// <summary>Where its first arm points, clockwise from north (degrees).</summary>
        public float Angle { get; private set; }

        public void Tick(float deltaTime, float degreesPerSecond)
        {
            _turned = degreesPerSecond * deltaTime;
            Angle = Mathf.Repeat(Angle + _turned, 360f);
        }

        /// <param name="offset">Where they stand, seen from the middle (x east, y north).</param>
        /// <param name="above">Their feet are over it.</param>
        public SweepMeeting Meet(int player, Vector2 offset, bool above)
        {
            if (player < 0 || player >= _passes.Length)
            {
                return SweepMeeting.None;
            }

            bool there = Touches(offset);
            Pass was = _passes[player];
            if (!there)
            {
                _passes[player] = Pass.Away;
                return was == Pass.Above ? SweepMeeting.Over : SweepMeeting.None;
            }

            if (was == Pass.Struck)
            {
                return SweepMeeting.None;
            }

            _passes[player] = above ? Pass.Above : Pass.Struck;
            return above ? SweepMeeting.None : SweepMeeting.Hit;
        }

        /// <summary>They are gone, or were put somewhere else: what was coming by is forgotten.</summary>
        public void Forget(int player)
        {
            if (player >= 0 && player < _passes.Length)
            {
                _passes[player] = Pass.Away;
            }
        }

        /// <summary>An arm is over this place, or has just gone over it.</summary>
        public bool Touches(Vector2 offset)
        {
            float far = offset.magnitude;
            if (far < _inner || far > _reach)
            {
                return false;
            }

            float half = Mathf.Asin(Mathf.Clamp01(_halfWidth / far)) * Mathf.Rad2Deg;
            float bearing = Mathf.Atan2(offset.x, offset.y) * Mathf.Rad2Deg;
            for (int i = 0; i < _arms; i++)
            {
                // From where it was a step ago to where it is now, and half its width on both sides.
                float ahead = Mathf.DeltaAngle(Angle + i * 360f / _arms, bearing);
                float low = Mathf.Min(0f, -_turned) - half, high = Mathf.Max(0f, -_turned) + half;
                if (ahead >= low && ahead <= high)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Until the next arm is over this place (s); never, for one out of its reach.</summary>
        public float TimeTo(Vector2 offset, float degreesPerSecond)
        {
            float far = offset.magnitude;
            if (far < _inner || far > _reach || Mathf.Approximately(degreesPerSecond, 0f))
            {
                return float.PositiveInfinity;
            }

            float bearing = Mathf.Atan2(offset.x, offset.y) * Mathf.Rad2Deg;
            float ahead = (bearing - Angle) * Mathf.Sign(degreesPerSecond);
            return Mathf.Repeat(ahead, 360f / _arms) / Mathf.Abs(degreesPerSecond);
        }
    }
}
