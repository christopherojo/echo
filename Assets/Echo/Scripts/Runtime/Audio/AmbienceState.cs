using System;
using Echo.Menus;

namespace Echo.Audio
{
    /// <summary>
    /// Engine-free ambient bed crossfade, ducking and calm gull timer logic.
    /// Crossfades smoothly between two beds over <see cref="CrossfadeDuration"/> seconds (default 1.5 s) at around
    /// -12 dB relative to effects, and schedules irregular gull one-shots (15–35 s) in open coastal scenes.
    /// </summary>
    public sealed class AmbienceState
    {
        /// <summary>Default bed level relative to SFX (~ -12 dB).</summary>
        public const float DefaultBaseVolume = 0.25f;
        public const float DefaultCrossfadeDuration = 1.5f;
        public const float MinGullInterval = 15f;
        public const float MaxGullInterval = 35f;

        readonly float _crossfadeDuration;
        readonly float _baseVolume;
        readonly Func<float> _nextUnit;

        float _fadeElapsed;
        float _duckFactor = 1f;
        float _duckTarget = 1f;
        float _duckHold;
        float _gullTimer;
        float _gullSilence;

        public AmbienceState(
            float crossfadeDuration = DefaultCrossfadeDuration,
            float baseVolume = DefaultBaseVolume,
            Func<float> nextUnit = null)
        {
            _crossfadeDuration = Math.Max(0.01f, crossfadeDuration);
            _baseVolume = Math.Max(0f, baseVolume);
            if (nextUnit != null)
            {
                _nextUnit = nextUnit;
            }
            else
            {
                var random = new Random();
                _nextUnit = () => (float)random.NextDouble();
            }

            _fadeElapsed = _crossfadeDuration;
            _gullTimer = NextGullDelay();
        }

        public float CrossfadeDuration => _crossfadeDuration;
        public float BaseVolume => _baseVolume;
        public AmbienceBed FromBed { get; private set; } = AmbienceBed.None;
        public AmbienceBed ToBed { get; private set; } = AmbienceBed.None;
        public bool GullsEnabled { get; set; }

        /// <summary>0 at start of crossfade, 1 when complete.</summary>
        public float CrossfadeProgress => Math.Min(1f, Math.Max(0f, _fadeElapsed / _crossfadeDuration));

        /// <summary>Linear weight (0..1) for <see cref="FromBed"/> before base volume and ducking.</summary>
        public float FromWeight => FromBed == AmbienceBed.None ? 0f : 1f - CrossfadeProgress;

        /// <summary>Linear weight (0..1) for <see cref="ToBed"/> before base volume and ducking.</summary>
        public float ToWeight => ToBed == AmbienceBed.None ? 0f : CrossfadeProgress;

        /// <summary>Current duck multiplier (1 = full bed level, lower while ducked by parry or bells).</summary>
        public float DuckGain => _duckFactor;

        /// <summary>Final output volume for <see cref="FromBed"/>.</summary>
        public float FromVolume => FromWeight * _baseVolume * _duckFactor;

        /// <summary>Final output volume for <see cref="ToBed"/>.</summary>
        public float ToVolume => ToWeight * _baseVolume * _duckFactor;

        /// <summary>Seconds remaining before the next gull one-shot when <see cref="GullsEnabled"/> is true.</summary>
        public float GullTimer => _gullTimer;

        /// <summary>Maps a scene name to its default ambient bed.</summary>
        public static AmbienceBed BedForScene(string sceneName)
        {
            switch (sceneName)
            {
                case SceneNames.WarFront:
                case SceneNames.SaltPans:
                case SceneNames.TideLock:
                    return AmbienceBed.Harbour;
                case SceneNames.Awakening:
                case SceneNames.Fenlight:
                case SceneNames.FenFerry:
                    return AmbienceBed.UnderSalt;
                case SceneNames.Highmarch:
                case SceneNames.MusterGround:
                case SceneNames.BuriedPass:
                case SceneNames.TangledMile:
                case SceneNames.Ashforge:
                case SceneNames.Greenwood:
                case SceneNames.LastSpan:
                case SceneNames.CombatArena:
                case SceneNames.TrainingGround:
                    return AmbienceBed.HighWind;
                default:
                    return AmbienceBed.None;
            }
        }

        /// <summary>Whether calm coastal gull one-shots should play in <paramref name="sceneName"/>.</summary>
        public static bool GullsForScene(string sceneName)
        {
            return sceneName == SceneNames.WarFront || sceneName == SceneNames.SaltPans;
        }

        /// <summary>Starts crossfading from the current bed to <paramref name="bed"/> over <see cref="CrossfadeDuration"/>.</summary>
        public void SetBed(AmbienceBed bed, bool immediate = false)
        {
            if (bed == ToBed && (!immediate || CrossfadeProgress >= 1f))
            {
                return;
            }

            if (immediate)
            {
                FromBed = AmbienceBed.None;
                ToBed = bed;
                _fadeElapsed = _crossfadeDuration;
                return;
            }

            FromBed = ToBed;
            ToBed = bed;
            _fadeElapsed = 0f;
        }

        /// <summary>Briefly ducks the ambient bed (e.g. when a parry or bell rings).</summary>
        public void Duck(float duckFraction = 0.45f, float holdSeconds = 0.55f)
        {
            float clamped = Math.Min(0.9f, Math.Max(0f, duckFraction));
            float target = 1f - clamped;
            if (target < _duckTarget)
            {
                _duckTarget = target;
            }

            if (holdSeconds > _duckHold)
            {
                _duckHold = holdSeconds;
            }
        }

        /// <summary>Pauses gull calls for <paramref name="silenceSeconds"/> (e.g. after the sentry alarm).</summary>
        public void InterruptGulls(float silenceSeconds)
        {
            if (silenceSeconds > _gullSilence)
            {
                _gullSilence = silenceSeconds;
            }
        }

        /// <summary>Advances crossfade, ducking and gull timer. Returns true on the tick a gull one-shot should play.</summary>
        public bool Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return false;
            }

            if (_fadeElapsed < _crossfadeDuration)
            {
                _fadeElapsed = Math.Min(_crossfadeDuration, _fadeElapsed + deltaTime);
                if (_fadeElapsed >= _crossfadeDuration)
                {
                    FromBed = AmbienceBed.None;
                }
            }

            if (_duckHold > 0f)
            {
                _duckHold = Math.Max(0f, _duckHold - deltaTime);
                _duckFactor = MoveTowards(_duckFactor, _duckTarget, deltaTime * 8f);
                if (_duckHold <= 0f)
                {
                    _duckTarget = 1f;
                }
            }
            else if (_duckFactor < 1f)
            {
                _duckFactor = MoveTowards(_duckFactor, 1f, deltaTime * 1.4f);
            }

            if (!GullsEnabled)
            {
                return false;
            }

            if (_gullSilence > 0f)
            {
                _gullSilence = Math.Max(0f, _gullSilence - deltaTime);
                return false;
            }

            _gullTimer -= deltaTime;
            if (_gullTimer <= 0f)
            {
                _gullTimer = NextGullDelay();
                return true;
            }

            return false;
        }

        float NextGullDelay()
        {
            float u = _nextUnit();
            if (u < 0f)
            {
                u = 0f;
            }
            else if (u > 1f)
            {
                u = 1f;
            }

            return MinGullInterval + u * (MaxGullInterval - MinGullInterval);
        }

        static float MoveTowards(float current, float target, float maxDelta)
        {
            if (Math.Abs(target - current) <= maxDelta)
            {
                return target;
            }

            return current + Math.Sign(target - current) * maxDelta;
        }
    }
}
