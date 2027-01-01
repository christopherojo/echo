using System;

namespace Echo.Mile
{
    public enum KnotBlow
    {
        None,

        /// <summary>It gives a little and springs back.</summary>
        Bends,
        Breaks,
    }

    /// <summary>
    /// A knot of roots across the way. A heavy blow whose blade an echo has struck breaks it at once. Any other only bends it; the one on the
    /// course gives way after enough of them, and is there again a while later for whoever comes next.
    /// </summary>
    public sealed class KnotState
    {
        readonly float _tough;
        readonly float _after;
        float _taken;

        /// <param name="tough">So many light blows break it, a heavy one counts as three; 0 for never.</param>
        /// <param name="after">Broken for so long (s); 0 for good.</param>
        public KnotState(float tough, float after)
        {
            _tough = Math.Max(0f, tough);
            _after = Math.Max(0f, after);
        }

        public bool IsBroken { get; private set; }

        /// <summary>How far the last blow bent it, 1 to 0 (<see cref="Tick"/>).</summary>
        public float Bend { get; private set; }

        /// <summary>Since it broke (s).</summary>
        public float SinceBroken { get; private set; }

        /// <summary>How much of it is cut already, 0 to 1.</summary>
        public float Cut => _tough > 0f ? Math.Min(1f, _taken / _tough) : 0f;

        public KnotBlow Strike(bool struckByEcho, bool heavy)
        {
            if (IsBroken)
            {
                return KnotBlow.None;
            }

            Bend = heavy ? 1f : 0.45f;
            _taken += heavy ? 3f : 1f;
            return struckByEcho || (_tough > 0f && _taken >= _tough) ? Break() : KnotBlow.Bends;
        }

        public KnotBlow Break()
        {
            IsBroken = true;
            SinceBroken = 0f;
            _taken = 0f;
            return KnotBlow.Breaks;
        }

        public void Grow()
        {
            IsBroken = false;
            _taken = 0f;
        }

        /// <param name="inTheWay">Somebody stands where it will be: it waits for them to go.</param>
        /// <returns>True at the moment it has grown again.</returns>
        public bool Tick(float deltaTime, bool inTheWay)
        {
            Bend = Math.Max(0f, Bend - deltaTime * 2.5f);
            if (!IsBroken)
            {
                return false;
            }

            SinceBroken += deltaTime;
            if (_after <= 0f || SinceBroken < _after || inTheWay)
            {
                return false;
            }

            Grow();
            return true;
        }
    }
}
