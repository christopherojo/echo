using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>The ring of light that runs along a shield from where a blow landed.</summary>
    public struct ShieldRing
    {
        public Vector3 From { get; private set; }
        float _time;
        bool _runs;

        public void Strike(Vector3 from)
        {
            From = from;
            _time = 0f;
            _runs = true;
        }

        public void Tick(float deltaTime, HitZonesConfig config)
        {
            _time += deltaTime;
            _runs &= _time < config.RingTime;
        }

        public bool Runs => _runs;

        /// <summary>How far its front has come (m): fast at first, as a ring in water is not, but as a ringing plate is.</summary>
        public float Radius(HitZonesConfig config)
        {
            float gone = Mathf.Clamp01(_time / config.RingTime);
            return config.RingReach * (1f - (1f - gone) * (1f - gone));
        }

        /// <summary>How bright it still is (0 to 1).</summary>
        public float Bright(HitZonesConfig config) => _runs ? Mathf.Clamp01(1.6f * (1f - _time / config.RingTime)) : 0f;
    }
}
