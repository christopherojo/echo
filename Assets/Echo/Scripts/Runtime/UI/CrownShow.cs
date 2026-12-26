namespace Echo.UI
{
    /// <summary>
    /// How the picture of the crown goes, second by second: it comes out of the dark as far as it is whole, the new piece rises
    /// and settles into its gap, the next empty place wakes, and it is gone again. No engine in it.
    /// </summary>
    public sealed class CrownShow
    {
        public const float DefaultLength = 2.9f;
        const float ComesAt = 0.3f;
        const float FadeTime = 0.35f;

        readonly float _length;
        readonly float _settlesAt;

        public CrownShow(float length = DefaultLength)
        {
            _length = length < 0.6f ? 0.6f : length;
            _settlesAt = _length * 0.42f;
        }

        public float Time { get; private set; }
        public bool HasSettled => Time >= _settlesAt;
        public bool IsOver => Time >= _length;

        /// <param name="screenTaken">Something else has the screen: it waits, or stays as it is.</param>
        /// <returns>True at the moment the piece settles.</returns>
        public bool Tick(float deltaTime, bool screenTaken)
        {
            if (screenTaken)
            {
                return false;
            }

            bool before = HasSettled;
            Time += deltaTime;
            return HasSettled && !before;
        }

        /// <summary>How much of the page is there, 0 to 1.</summary>
        public float Page => Smooth(Time / FadeTime) * Smooth((_length - Time) / FadeTime);

        /// <summary>Of the new piece's way into its gap, 0 to 1.</summary>
        public float Way => Smooth((Time - ComesAt) / (_settlesAt - ComesAt));

        /// <summary>From 1 at the moment it settles down to 0.</summary>
        public float Flash => HasSettled ? Fall((Time - _settlesAt) / 0.7f) : 0f;

        /// <summary>How awake the next empty place is, 0 to 1.</summary>
        public float Next => Smooth((Time - _settlesAt - 0.3f) / 0.4f);

        static float Clamp(float t) => t < 0f ? 0f : t > 1f ? 1f : t;

        static float Fall(float t)
        {
            float left = 1f - Clamp(t);
            return left * left;
        }

        static float Smooth(float t)
        {
            t = Clamp(t);
            return t * t * (3f - 2f * t);
        }
    }
}
