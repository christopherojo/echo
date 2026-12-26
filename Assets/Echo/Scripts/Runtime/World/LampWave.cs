using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// Light that runs along a line of lamps, engine-free. Once it is started it goes from the first lamp to the last, leaves each one
    /// burning, and from then on brighter waves follow it the same way. A call runs the other way, once, and leaves nothing behind.
    /// </summary>
    public sealed class LampWave
    {
        /// <summary>What a lamp keeps once the light has passed it.</summary>
        public const float Rest = 0.4f;

        /// <summary>From one wave to the next, and how far a wave reaches to either side (lamps).</summary>
        const float Apart = 8f, Reach = 2f;

        readonly int _lamps;
        readonly float _speed;
        float _time;
        float _back = -Reach;

        /// <param name="speed">Lamps a second.</param>
        public LampWave(int lamps, float speed)
        {
            _lamps = lamps;
            _speed = speed;
        }

        public bool Runs { get; private set; }

        /// <summary>The light has reached the last lamp.</summary>
        public bool HasArrived => Runs && Front >= _lamps - 1;

        /// <summary>A call is on its way back.</summary>
        public bool IsCalling => _back > -Reach;

        float Front => _time * _speed;

        public void Start() => Runs = true;

        /// <summary>It has burnt from the first lamp to the last for long.</summary>
        public void Finish()
        {
            Runs = true;
            _time = Mathf.Max(_time, _lamps / _speed);
        }

        /// <summary>Shows where the line comes from: a light goes from the last lamp to the first. Nothing while the line itself is lit.</summary>
        public void Call()
        {
            if (!Runs && !IsCalling)
            {
                _back = _lamps - 1;
            }
        }

        public void Tick(float deltaTime)
        {
            _time += Runs ? deltaTime : 0f;
            _back = Runs ? -Reach : Mathf.Max(-Reach, _back - _speed * deltaTime);
        }

        /// <summary>How bright a lamp is, 0 to 1.</summary>
        public float Glow(int lamp)
        {
            if (!Runs)
            {
                return IsCalling ? Mathf.Clamp01(1f - Mathf.Abs(lamp - _back) / Reach) : 0f;
            }

            if (lamp > Front)
            {
                return 0f;
            }

            float behind = Mathf.Repeat(Front - lamp, Apart);
            return Mathf.Lerp(Rest, 1f, 1f - Mathf.Min(behind, Apart - behind) / Reach);
        }
    }
}
