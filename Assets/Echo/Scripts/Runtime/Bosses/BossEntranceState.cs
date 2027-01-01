namespace Echo.Bosses
{
    /// <summary>
    /// Pure timing and once-per-boss state for a boss entrance camera reveal. Short (1.8 s), skippable after 0.25 s,
    /// plays once per boss fight (never repeats after a checkpoint retry), and never blocks gameplay input.
    /// </summary>
    public sealed class BossEntranceState
    {
        public const float DefaultDuration = 1.8f;
        public const float DefaultSkipDelay = 0.25f;

        readonly float _duration;
        readonly float _skipDelay;

        public float Duration => _duration;
        public float SkipDelay => _skipDelay;
        public float Elapsed { get; private set; }
        public bool HasPlayed { get; private set; }
        public bool IsActive { get; private set; }
        public bool WasSkipped { get; private set; }

        public bool CanSkip => IsActive && Elapsed >= _skipDelay;

        public BossEntranceState(float duration = DefaultDuration, float skipDelay = DefaultSkipDelay)
        {
            _duration = duration > 0.01f ? duration : DefaultDuration;
            _skipDelay = skipDelay >= 0f ? skipDelay : 0f;
        }

        /// <summary>Starts the entrance once per boss instance. Returns false if already played or active.</summary>
        public bool TryBegin()
        {
            if (HasPlayed || IsActive)
            {
                return false;
            }

            HasPlayed = true;
            IsActive = true;
            WasSkipped = false;
            Elapsed = 0f;
            return true;
        }

        /// <summary>The boss is met in the longer scene instead (<see cref="BossNoticeScene"/>): that counts as played. False if it has been already.</summary>
        public bool TryTell()
        {
            if (HasPlayed)
            {
                return false;
            }

            HasPlayed = true;
            return true;
        }

        /// <summary>Advances the reveal timer; optionally skips once past <see cref="SkipDelay"/>.</summary>
        public void Tick(float deltaTime, bool skipPressed = false)
        {
            if (!IsActive)
            {
                return;
            }

            if (deltaTime > 0f)
            {
                Elapsed += deltaTime;
            }

            if (skipPressed && Elapsed >= _skipDelay)
            {
                Finish(skipped: true);
                return;
            }

            if (Elapsed >= _duration)
            {
                Finish(skipped: false);
            }
        }

        /// <summary>Skips immediately if past <see cref="SkipDelay"/>. Returns true when skipped.</summary>
        public bool TrySkip()
        {
            if (!CanSkip)
            {
                return false;
            }

            Finish(skipped: true);
            return true;
        }

        /// <summary>0..1 letterbox bar visibility: smooth fade-in over 0.25 s and fade-out over the final 0.35 s.</summary>
        public float LetterboxAlpha
        {
            get
            {
                if (!IsActive)
                {
                    return 0f;
                }

                float fadeIn = Smooth01(Elapsed / 0.25f);
                float fadeOut = Smooth01((_duration - Elapsed) / 0.35f);
                return fadeIn < fadeOut ? fadeIn : fadeOut;
            }
        }

        /// <summary>0..1 bold boss title card opacity: rises after 0.15 s, clears cleanly by the end.</summary>
        public float TitleAlpha
        {
            get
            {
                if (!IsActive)
                {
                    return 0f;
                }

                float fadeIn = Smooth01((Elapsed - 0.12f) / 0.28f);
                float fadeOut = Smooth01((_duration - Elapsed) / 0.35f);
                return fadeIn < fadeOut ? fadeIn : fadeOut;
            }
        }

        /// <summary>0..1 gentle camera focus blend toward the boss, releasing smoothly back to the party.</summary>
        public float CameraFocusWeight
        {
            get
            {
                if (!IsActive)
                {
                    return 0f;
                }

                float fadeIn = Smooth01(Elapsed / 0.32f);
                float fadeOut = Smooth01((_duration - Elapsed) / 0.55f);
                return fadeIn < fadeOut ? fadeIn : fadeOut;
            }
        }

        void Finish(bool skipped)
        {
            IsActive = false;
            WasSkipped = skipped;
            Elapsed = _duration;
        }

        static float Smooth01(float value)
        {
            if (value <= 0f)
            {
                return 0f;
            }

            if (value >= 1f)
            {
                return 1f;
            }

            return value * value * (3f - 2f * value);
        }
    }
}
