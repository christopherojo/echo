using System;
using System.Text;

namespace Echo.UI
{
    /// <summary>
    /// Engine-independent timing and display curve state for the boss victory beat: a crisp 0.42 s slow-mo ramp
    /// (dips to 0.24x for 0.18 s, smoothly eases back to 1.0x over 0.24 s) paired with a minimalist 2.4 s banner fade.
    /// Triggers once per encounter and never overrides pause (<c>Time.timeScale == 0</c>).
    /// </summary>
    public sealed class BossVictoryState
    {
        public const float DefaultSlowMoDipScale = 0.24f;
        public const float DefaultSlowMoHoldDuration = 0.18f;
        public const float DefaultSlowMoEaseDuration = 0.24f;
        public const float DefaultSlowMoTotalDuration = DefaultSlowMoHoldDuration + DefaultSlowMoEaseDuration;
        public const float DefaultBannerDuration = 2.4f;
        public const string DisarmedBossTitle = "GUARD-LORD";

        readonly float _slowMoDipScale;
        readonly float _slowMoHoldDuration;
        readonly float _slowMoEaseDuration;
        readonly float _bannerDuration;

        public BossVictoryState(
            float slowMoDipScale = DefaultSlowMoDipScale,
            float slowMoHoldDuration = DefaultSlowMoHoldDuration,
            float slowMoEaseDuration = DefaultSlowMoEaseDuration,
            float bannerDuration = DefaultBannerDuration)
        {
            _slowMoDipScale = Clamp(slowMoDipScale, 0.05f, 1f);
            _slowMoHoldDuration = slowMoHoldDuration >= 0f ? slowMoHoldDuration : DefaultSlowMoHoldDuration;
            _slowMoEaseDuration = slowMoEaseDuration > 0.001f ? slowMoEaseDuration : DefaultSlowMoEaseDuration;
            _bannerDuration = bannerDuration > 0.01f ? bannerDuration : DefaultBannerDuration;
            BossTitle = string.Empty;
        }

        public float SlowMoTotalDuration => _slowMoHoldDuration + _slowMoEaseDuration;
        public float BannerDuration => _bannerDuration;
        public float TotalDuration => SlowMoTotalDuration > _bannerDuration ? SlowMoTotalDuration : _bannerDuration;

        public bool HasTriggered { get; private set; }
        public bool IsActive { get; private set; }
        public float Elapsed { get; private set; }
        public string BossTitle { get; private set; }

        /// <summary>True while the slow-mo ramp is still running and owns <c>Time.timeScale</c> (when unpaused).</summary>
        public bool IsSlowMoActive => IsActive && Elapsed < SlowMoTotalDuration;

        /// <summary>"DISARMED" when defeating the Guard-lord; "DEFEATED" for every other boss.</summary>
        public string OutcomeWord => IsDisarmedBoss(BossTitle) ? "DISARMED" : "DEFEATED";

        /// <summary>Spaced uppercase outcome text matching the minimalist drawn card style.</summary>
        public string SpacedOutcome => SpaceLetters(OutcomeWord);

        /// <summary>0..1-friendly slow-mo time scale curve: dips cleanly to 0.24x for 0.18 s, eases back to 1.0x over 0.24 s.</summary>
        public float TimeScale
        {
            get
            {
                if (!IsActive || Elapsed >= SlowMoTotalDuration)
                {
                    return 1f;
                }

                if (Elapsed <= _slowMoHoldDuration)
                {
                    return _slowMoDipScale;
                }

                float t = Clamp01((Elapsed - _slowMoHoldDuration) / _slowMoEaseDuration);
                float ease = t * t * (3f - 2f * t);
                return _slowMoDipScale + (1f - _slowMoDipScale) * ease;
            }
        }

        /// <summary>Safe time scale respecting <paramref name="isPaused"/> so pause always holds 0.</summary>
        public float ComputeTimeScale(bool isPaused) => isPaused ? 0f : TimeScale;

        /// <summary>0..1 opacity for the victory banner over the 2.4 s unscaled display window.</summary>
        public float BannerAlpha
        {
            get
            {
                if (!IsActive || Elapsed >= _bannerDuration)
                {
                    return 0f;
                }

                float fadeIn = Smooth01((Elapsed - 0.08f) / 0.30f);
                float fadeOut = Smooth01((_bannerDuration - Elapsed) / 0.55f);
                return fadeIn < fadeOut ? fadeIn : fadeOut;
            }
        }

        /// <summary>0..1 width expansion for the warm-gold hairline rule under the outcome word.</summary>
        public float RuleWidthFraction
        {
            get
            {
                if (!IsActive || Elapsed >= _bannerDuration)
                {
                    return 0f;
                }

                float t = Clamp01((Elapsed - 0.05f) / 0.50f);
                float inv = 1f - t;
                return 1f - inv * inv * inv;
            }
        }

        /// <summary>0..1 soft warm-gold glow bloom peaking shortly after trigger and fading smoothly with the card.</summary>
        public float GlowAlpha
        {
            get
            {
                if (!IsActive || Elapsed >= _bannerDuration)
                {
                    return 0f;
                }

                float rise = Smooth01(Elapsed / 0.22f);
                float settle = Smooth01((_bannerDuration - Elapsed) / 0.85f);
                float tail = 1f - 0.35f * Clamp01((Elapsed - 0.25f) / 0.9f);
                return (rise < settle ? rise : settle) * tail;
            }
        }

        /// <summary>Starts the victory beat once per encounter state. Returns false if already triggered.</summary>
        public bool TryTrigger(string bossTitle)
        {
            if (HasTriggered)
            {
                return false;
            }

            HasTriggered = true;
            IsActive = true;
            Elapsed = 0f;
            BossTitle = (bossTitle ?? string.Empty).Trim();
            return true;
        }

        /// <summary>Advances the victory beat using unscaled time; does nothing while paused.</summary>
        public void Tick(float unscaledDeltaTime, bool isPaused = false)
        {
            if (!IsActive || isPaused || unscaledDeltaTime <= 0f)
            {
                return;
            }

            Elapsed += unscaledDeltaTime;
            if (Elapsed >= TotalDuration)
            {
                Elapsed = TotalDuration;
                IsActive = false;
            }
        }

        /// <summary>Immediately clears active state (for clean scene unload or test resets).</summary>
        public void Reset()
        {
            HasTriggered = false;
            IsActive = false;
            Elapsed = 0f;
            BossTitle = string.Empty;
        }

        public static bool IsDisarmedBoss(string bossTitle)
        {
            if (string.IsNullOrWhiteSpace(bossTitle))
            {
                return false;
            }

            return string.Equals(bossTitle.Trim(), DisarmedBossTitle, StringComparison.OrdinalIgnoreCase);
        }

        public static string SpaceLetters(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            string upper = text.ToUpperInvariant();
            var builder = new StringBuilder(upper.Length * 2);
            for (int i = 0; i < upper.Length; i++)
            {
                if (i > 0)
                {
                    builder.Append(' ');
                }

                builder.Append(upper[i]);
            }

            return builder.ToString();
        }

        static float Clamp(float value, float min, float max) => value < min ? min : (value > max ? max : value);
        static float Clamp01(float value) => value < 0f ? 0f : (value > 1f ? 1f : value);

        static float Smooth01(float value)
        {
            float t = Clamp01(value);
            return t * t * (3f - 2f * t);
        }
    }
}
