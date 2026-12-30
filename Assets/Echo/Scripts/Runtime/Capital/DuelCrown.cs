using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// The crown while they fight over it: it trembles on its stand, flies over the hall and hangs there, whole and slowly turning, comes down to
    /// them, and goes over somebody's head or back to where it stood.
    /// </summary>
    public sealed class DuelCrown
    {
        /// <summary>In the air it rises and sinks so much (m) and turns so fast (degrees a second).</summary>
        const float Breathes = 0.1f, Spins = 20f;

        readonly Transform _crown;
        readonly Quaternion _stood;
        readonly Vector3 _whole;

        // Where it goes from and to, without its breathing; its size, times itself; how far it is off its stand, 0 to 1; and how far it has turned (degrees).
        Vector3 _from, _to, _at;
        float _sizeFrom = 1f, _sizeTo = 1f, _size = 1f, _airFrom, _airTo, _air, _turnFrom, _turnTo, _turn;
        float _arc, _length = 1f, _way = 1f, _time;

        public DuelCrown(Transform crown)
        {
            _crown = crown;
            Home = _from = _to = _at = crown.position;
            _stood = crown.rotation;
            _whole = crown.localScale;
        }

        /// <summary>Its stand.</summary>
        public Vector3 Home { get; }

        /// <summary>It is where it was told to go.</summary>
        public bool HasArrived => _way >= 1f;

        /// <summary>It stands on its stand.</summary>
        public bool IsHome => HasArrived && _airTo <= 0f;

        /// <summary>Something pulls at it: more and more, until it is gone.</summary>
        /// <param name="share">0 to 1.</param>
        /// <param name="time">Since that began (s).</param>
        public void Tremble(float share, float time) =>
            _crown.position = Home + new Vector3(Mathf.Sin(time * 71f), Mathf.Sin(time * 53f), Mathf.Sin(time * 61f)) * (0.05f * share * share);

        /// <summary>Off to another place in the air.</summary>
        /// <param name="size">Times itself.</param>
        /// <param name="arc">How much higher it goes on its way (m).</param>
        /// <param name="length">How long it needs (s).</param>
        public void Go(Vector3 to, float size, float arc, float length)
        {
            Leave(to, size, arc, length);
            _airTo = 1f;
            _turnTo = _turn + (_airFrom < 1f ? 360f : Spins * _length);
        }

        /// <summary>Back to its stand, as it stood there.</summary>
        public void GoHome(float arc, float length)
        {
            if (IsHome)
            {
                return;
            }

            Leave(Home, 1f, arc, length);
            _airTo = 0f;
            _turnTo = Mathf.Ceil((_turn + 90f) / 360f) * 360f;
        }

        void Leave(Vector3 to, float size, float arc, float length)
        {
            (_from, _sizeFrom, _airFrom, _turnFrom) = (_at, _size, _air, _turn);
            (_to, _sizeTo, _arc, _length, _way) = (to, size, arc, Mathf.Max(0.05f, length), 0f);
        }

        /// <summary>The place it goes to, or hangs at, has moved.</summary>
        public void Follow(Vector3 to) => _to = to;

        /// <summary>Goes on by a frame.</summary>
        public void Tick(float dt)
        {
            _time += dt;
            bool flew = _way < 1f;
            _way = Mathf.MoveTowards(_way, 1f, dt / _length);
            float t = Mathf.SmoothStep(0f, 1f, _way);
            _size = Mathf.Lerp(_sizeFrom, _sizeTo, t);
            _air = Mathf.Lerp(_airFrom, _airTo, t);
            _turn = flew ? Mathf.Lerp(_turnFrom, _turnTo, t) : _turn + Spins * dt * _airTo;
            _at = Vector3.Lerp(_from, _to, t) + Vector3.up * (_arc * Mathf.Sin(t * Mathf.PI));
            if (IsHome)
            {
                _turn = 0f;
                _crown.SetPositionAndRotation(Home, _stood);
                _crown.localScale = _whole;
                return;
            }

            _crown.position = _at + Vector3.up * (Breathes * _air * Mathf.Sin(_time * 1.6f));
            _crown.rotation = Quaternion.AngleAxis(_turn, Vector3.up) * _stood;
            _crown.localScale = _whole * _size;
        }
    }
}
