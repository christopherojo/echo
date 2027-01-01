using System;
using Echo.Menus;

namespace Echo.Audio
{
    /// <summary>Bespoke stereo biome ambient soundscape beds introduced in Wave 7.</summary>
    public enum BiomeAmbienceKind
    {
        None,
        MeadowWind,
        CoastSurf,
        AlpineWind,
        ForgeEmbers,
        MarshNight,
        Gorge,
        PostRoad,
    }

    /// <summary>
    /// Pure-C# biome mapping, smooth fade-in, pause ducking, and combat-ducking logic for <see cref="AmbientBedRig"/>.
    /// Zero UnityEngine dependencies so every transition can be verified deterministically in EditMode tests.
    /// </summary>
    public sealed class AmbientBedLogic
    {
        /// <summary>Default smooth fade-in duration on scene load (seconds).</summary>
        public const float DefaultFadeInDuration = 1.2f;

        /// <summary>Subtle default ambience bed level so music and combat stay crystal-clear.</summary>
        public const float DefaultBaseVolume = 0.16f;

        /// <summary>Rate at which the bed ducks to silence on pause and recovers on resume (per second).</summary>
        public const float DefaultPauseDuckRate = 4.5f;

        readonly float _fadeInDuration;
        readonly float _baseVolume;
        readonly float _pauseDuckRate;

        float _fadeElapsed;
        float _pauseGain = 1f;
        float _duckGain = 1f;
        float _duckTarget = 1f;
        float _duckHold;
        float _fog;
        float _overGain = 1f;

        public AmbientBedLogic(
            BiomeAmbienceKind kind,
            float fadeInDuration = DefaultFadeInDuration,
            float baseVolume = DefaultBaseVolume,
            float pauseDuckRate = DefaultPauseDuckRate)
        {
            Kind = kind;
            _fadeInDuration = Math.Max(0.01f, fadeInDuration);
            _baseVolume = Math.Max(0f, baseVolume);
            _pauseDuckRate = Math.Max(0.1f, pauseDuckRate);
            _fadeElapsed = 0f;
        }

        public BiomeAmbienceKind Kind { get; }
        public float FadeInDuration => _fadeInDuration;
        public float BaseVolume => _baseVolume;

        /// <summary>Linear fade-in progress in [0, 1].</summary>
        public float FadeProgress => Kind == BiomeAmbienceKind.None
            ? 0f
            : Clamp01(_fadeElapsed / _fadeInDuration);

        /// <summary>Smoothstep fade-in weight in [0, 1] for an organic breath-in on scene load.</summary>
        public float FadeWeight
        {
            get
            {
                float t = FadeProgress;
                return t * t * (3f - 2f * t);
            }
        }

        /// <summary>Current pause multiplier: 1 during play, smoothly reaches 0 while paused.</summary>
        public float PauseGain => _pauseGain;

        /// <summary>Current temporary ducking multiplier (1 normally, lowered during parries/bells).</summary>
        public float DuckGain => _duckGain;

        /// <summary>
        /// How much of the waking's fog lies over the scene (0 to 1): its wind takes the place of the biome's bed, whose birds would
        /// give the morning away.
        /// </summary>
        public float Fog
        {
            get => _fog;
            set => _fog = Clamp01(value);
        }

        /// <summary>The bed goes silent for good: other things are heard now.</summary>
        public bool IsOver { get; set; }

        /// <summary>The fog's wind against the beds of the biomes: there it is nearly all one hears.</summary>
        public const float FogLoudness = 2.2f;

        /// <summary>True when a biome ambience bed is assigned for this scene.</summary>
        public bool HasBed => Kind != BiomeAmbienceKind.None;

        /// <summary>
        /// Maps a scene name (case-insensitive) to its bespoke living biome ambient bed.
        /// Returns <see cref="BiomeAmbienceKind.None"/> for MainMenu, the two old test rooms (Arena, Training), and unknown scenes.
        /// </summary>
        public static BiomeAmbienceKind ForScene(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                return BiomeAmbienceKind.None;
            }

            string key = sceneName.Trim();

            if (EqualsIgnoreCase(key, SceneNames.Awakening)
                || EqualsIgnoreCase(key, SceneNames.Greenwood)
                || EqualsIgnoreCase(key, SceneNames.LostValley)
                || EqualsIgnoreCase(key, SceneNames.CombatArena)
                || EqualsIgnoreCase(key, SceneNames.TrainingGround))
            {
                return BiomeAmbienceKind.MeadowWind;
            }

            if (EqualsIgnoreCase(key, SceneNames.WarFront)
                || EqualsIgnoreCase(key, SceneNames.SaltPans)
                || EqualsIgnoreCase(key, SceneNames.TideLock))
            {
                return BiomeAmbienceKind.CoastSurf;
            }

            if (EqualsIgnoreCase(key, SceneNames.Highmarch) || EqualsIgnoreCase(key, SceneNames.BuriedPass) || EqualsIgnoreCase(key, SceneNames.MusterGround))
            {
                return BiomeAmbienceKind.AlpineWind;
            }

            if (EqualsIgnoreCase(key, SceneNames.LastSpan))
            {
                return BiomeAmbienceKind.Gorge;
            }

            if (EqualsIgnoreCase(key, SceneNames.TangledMile))
            {
                return BiomeAmbienceKind.PostRoad;
            }

            if (EqualsIgnoreCase(key, SceneNames.Ashforge))
            {
                return BiomeAmbienceKind.ForgeEmbers;
            }

            if (EqualsIgnoreCase(key, SceneNames.Fenlight) || EqualsIgnoreCase(key, SceneNames.FenFerry) || EqualsIgnoreCase(key, SceneNames.OldCapital))
            {
                return BiomeAmbienceKind.MarshNight;
            }

            // MainMenu (has dedicated Title theme with pear-blossom wind), Arena, Training, Level01, unknown -> silent.
            return BiomeAmbienceKind.None;
        }

        /// <summary>Briefly ducks the ambient bed so parries and lock bells stay crisp.</summary>
        public void Duck(float duckFraction = 0.45f, float holdSeconds = 0.55f)
        {
            float clamped = Clamp01(Math.Min(0.9f, duckFraction));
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

        /// <summary>Advances fade-in, pause ducking, and temporary combat ducking by <paramref name="deltaTime"/>.</summary>
        public void Tick(float deltaTime, bool paused)
        {
            if (deltaTime <= 0f || !HasBed)
            {
                return;
            }

            float targetPause = paused ? 0f : 1f;
            _pauseGain = MoveTowards(_pauseGain, targetPause, _pauseDuckRate * deltaTime);
            _overGain = MoveTowards(_overGain, IsOver ? 0f : 1f, deltaTime);

            // Only advance initial scene fade-in while unpaused so pausing during load doesn't jump volume.
            if (!paused && _fadeElapsed < _fadeInDuration)
            {
                _fadeElapsed = Math.Min(_fadeInDuration, _fadeElapsed + deltaTime);
            }

            if (_duckHold > 0f)
            {
                _duckHold = Math.Max(0f, _duckHold - deltaTime);
                _duckGain = MoveTowards(_duckGain, _duckTarget, deltaTime * 8f);
                if (_duckHold <= 0f)
                {
                    _duckTarget = 1f;
                }
            }
            else if (_duckGain < 1f)
            {
                _duckGain = MoveTowards(_duckGain, 1f, deltaTime * 1.4f);
            }
        }

        /// <summary>Final AudioSource volume scaled by the player's mix volume setting in [0, 1].</summary>
        public float ComputeVolume(float userVolumeScale)
        {
            return Whole(userVolumeScale) * (1f - _fog);
        }

        /// <summary>Volume of the wind in the waking's fog, for the same setting.</summary>
        public float ComputeFogVolume(float userVolumeScale)
        {
            return Whole(userVolumeScale) * _fog * FogLoudness;
        }

        float Whole(float userVolumeScale)
        {
            if (!HasBed)
            {
                return 0f;
            }

            return FadeWeight * _baseVolume * _pauseGain * _overGain * _duckGain * Clamp01(userVolumeScale);
        }

        static bool EqualsIgnoreCase(string a, string b)
        {
            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }

        static float Clamp01(float value)
        {
            if (value <= 0f)
            {
                return 0f;
            }

            return value >= 1f ? 1f : value;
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
