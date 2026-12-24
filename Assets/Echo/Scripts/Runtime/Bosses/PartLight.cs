using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The light in one part of a boss that can be hurt: out while the part is shut, a steady breath while it is open, and one flare as an
    /// opening begins. Only numbers; <see cref="BossHitZones"/> shows them.
    /// </summary>
    public sealed class PartLight
    {
        const float FlareRise = 0.07f;
        readonly HitZonesConfig _config;
        float _open, _near, _breath;
        float _flare = float.PositiveInfinity;
        bool _wide;

        public PartLight(HitZonesConfig config)
        {
            _config = config;
        }

        /// <summary>How bright it is: 0 shut, about 1 wide open, more in the flare.</summary>
        public float Bright { get; private set; }

        /// <summary>How far it is open, without breath or flare (0 to 1).</summary>
        public float Open => _open;

        /// <summary>It began to open wide in this step.</summary>
        public bool JustOpened { get; private set; }

        /// <summary>It began to shut in this step.</summary>
        public bool JustShut { get; private set; }

        /// <param name="open">A blow on it counts.</param>
        /// <param name="wide">It is an opening, not only a part that is never covered.</param>
        /// <param name="near">Somebody stands close enough to strike it.</param>
        /// <param name="worn">How much of the boss is gone (0 to 1).</param>
        public void Tick(float deltaTime, bool open, bool wide, bool near, float worn)
        {
            wide &= open;
            _flare += deltaTime;
            JustOpened = wide && !_wide;
            JustShut = !wide && _wide;
            _wide = wide;
            if (JustOpened && _flare > _config.FlareRest)
            {
                _flare = 0f;
                _breath = 0f; // it takes its first breath as it opens, so the breath starts at its height
            }

            float goal = wide ? 1f : open ? _config.Guarded : 0f;
            _open = Mathf.MoveTowards(_open, goal, deltaTime / (goal > _open ? _config.OpenTime : _config.ShutTime));
            _near = Mathf.MoveTowards(_near, near && open ? 1f : 0f, deltaTime / _config.NearTime);
            _breath = Mathf.Repeat(_breath + deltaTime / _config.BreathTime, 1f);
            float breath = 1f - _config.BreathDepth * (0.5f - 0.5f * Mathf.Cos(_breath * Mathf.PI * 2f));
            Bright = _open * (breath + _config.NearLight * _near + _config.WornLight * worn) + _config.Flare * Flare() * _open;
        }

        public void Clear()
        {
            _open = _near = Bright = 0f;
            _flare = float.PositiveInfinity;
            _wide = JustOpened = JustShut = false;
        }

        float Flare()
        {
            if (_flare >= _config.FlareTime)
            {
                return 0f;
            }

            if (_flare < FlareRise)
            {
                return _flare / FlareRise;
            }

            float left = 1f - (_flare - FlareRise) / Mathf.Max(0.001f, _config.FlareTime - FlareRise);
            return left * left;
        }
    }
}
