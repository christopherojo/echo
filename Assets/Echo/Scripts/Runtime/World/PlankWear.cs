using System;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// How worn one weak board is: standing on it wears it out, twice as fast for two, and it recovers while nobody does.
    /// Engine-free for tests.
    /// </summary>
    public sealed class PlankWear
    {
        readonly HighmarchConfig _config;
        bool _triggered;

        public PlankWear(HighmarchConfig config)
        {
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
        }

        /// <summary>0 when sound, 1 when it breaks.</summary>
        public float Wear { get; private set; }

        public bool IsBroken { get; private set; }

        /// <summary>True once a one-shot countdown has been latched.</summary>
        public bool IsTriggered => _triggered;

        /// <summary>Worn enough to shake, as a warning.</summary>
        public bool IsCreaking => !IsBroken && (_triggered || (Wear > 0f && Wear >= _config.BoardCreakFrom));

        /// <summary>Advances the board. True on the one tick it breaks.</summary>
        /// <param name="standing">How many players stand on it.</param>
        public bool Tick(int standing, float deltaTime)
        {
            if (IsBroken)
            {
                return false;
            }

            if (_config.OneShotTrigger)
            {
                if (standing > 0)
                {
                    _triggered = true;
                }

                if (!_triggered)
                {
                    return false;
                }

                float dropTime = Mathf.Max(0.05f, _config.OneShotDropTime);
                Wear = Mathf.Clamp01(Wear + deltaTime / dropTime);
                IsBroken = Wear >= 1f;
                return IsBroken;
            }

            float change = standing > 0 ? standing * deltaTime / _config.BoardHold : -_config.BoardMend * deltaTime;
            Wear = Mathf.Clamp01(Wear + change);
            IsBroken = Wear >= 1f;
            return IsBroken;
        }

        /// <summary>Whole again.</summary>
        public void Restore()
        {
            _triggered = false;
            Wear = 0f;
            IsBroken = false;
        }
    }
}
