using System;

namespace Echo.Audio
{
    /// <summary>
    /// The very start of the game: wind and hollow music in the fog, until somebody is told to be awake (<see cref="End"/>) or has
    /// simply walked off. Then the wind dies down and the Awakening's own music comes in.
    /// </summary>
    public sealed class WakingMusic
    {
        /// <summary>Whoever is this far from where they lay is up and walking (m).</summary>
        public const float WalkedOff = 2.5f;

        /// <summary>The change takes this long (s).</summary>
        public const float FadeTime = 5f;

        float _passed;

        public WakingMusic(bool asleep)
        {
            IsWaking = asleep;
            _passed = asleep ? 0f : FadeTime;
        }

        public bool IsWaking { get; private set; }

        /// <summary>How much of the fog's wind blows (1 to 0).</summary>
        public float Wind => IsWaking ? 1f : Math.Max(0f, 1f - _passed / FadeTime);

        public void End() => IsWaking = false;

        /// <param name="walked">How far anybody has come from where they lay (m).</param>
        /// <returns>True on the tick the waking is over.</returns>
        public bool Tick(float deltaTime, float walked)
        {
            if (IsWaking && walked > WalkedOff)
            {
                End();
            }

            if (IsWaking || _passed >= FadeTime)
            {
                return false;
            }

            bool first = _passed <= 0f;
            _passed += Math.Max(0f, deltaTime);
            return first && _passed > 0f;
        }
    }
}
