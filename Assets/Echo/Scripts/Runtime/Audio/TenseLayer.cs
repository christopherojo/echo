using System;

namespace Echo.Audio
{
    /// <summary>
    /// The tense layer over the music. Every piece has its own, in the same key and beat, so when the piece changes the layer goes
    /// silent first and comes back as the one that fits.
    /// </summary>
    public sealed class TenseLayer
    {
        /// <summary>A layer that no longer fits is gone in this long (s).</summary>
        public const float SwapTime = 0.8f;

        /// <summary>The piece this layer belongs to.</summary>
        public MusicTrack Under { get; private set; } = MusicTrack.None;

        /// <summary>How much of it is heard (0 to 1).</summary>
        public float Weight { get; private set; }

        /// <summary>True on the tick another layer has to be put on.</summary>
        public bool Swapped { get; private set; }

        /// <summary>True on the tick it begins to be heard: the moment to line it up with its piece.</summary>
        public bool Begins { get; private set; }

        /// <param name="playing">The piece that plays or is fading in.</param>
        /// <param name="tension">See <see cref="FightTension.Level"/>.</param>
        public void Tick(float deltaTime, MusicTrack playing, float tension)
        {
            Swapped = Begins = false;
            if (deltaTime <= 0f)
            {
                return;
            }

            if (playing != Under)
            {
                Weight = Math.Max(0f, Weight - deltaTime / SwapTime);
                if (Weight > 0f)
                {
                    return;
                }

                Under = playing;
                Swapped = true;
                return;
            }

            bool silent = Weight <= 0f;
            float step = deltaTime / SwapTime;
            Weight = tension > Weight ? Math.Min(tension, Weight + step) : Math.Max(tension, Weight - step);
            Begins = silent && Weight > 0f;
        }
    }
}
