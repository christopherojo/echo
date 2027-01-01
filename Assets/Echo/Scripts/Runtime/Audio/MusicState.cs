using System;
using Echo.Menus;

namespace Echo.Audio
{
    /// <summary>
    /// Engine-free biome and boss music state machine: maps scenes to original biome tracks, overrides to
    /// <see cref="MusicTrack.Boss"/> during boss fights, computes smooth 1.8 s crossfade weights, supports brief
    /// parry/bell ducking, and scales output by the player's <see cref="MusicVolume"/> setting.
    /// </summary>
    public sealed class MusicState
    {
        public const float DefaultCrossfadeDuration = 1.8f;
        public const float DefaultBaseVolume = 0.42f;
        public const float DefaultMusicVolume = 0.7f;

        /// <summary>The tense layer at its loudest, like <see cref="DefaultBaseVolume"/>.</summary>
        public const float TenseBaseVolume = 0.44f;

        /// <summary>The biome's piece steps back by this much under a full tense layer. The boss's doesn't: the layer is its last stretch.</summary>
        public const float TenseStepsBack = 0.3f;

        /// <summary>What is left of all music while the game is paused.</summary>
        public const float PausedShare = 0.4f;

        const float PauseRate = 1.8f;

        readonly float _crossfadeDuration;
        readonly float _baseVolume;

        float _fadeElapsed;
        float _fadeLength;
        float _pauseGain = 1f;
        float _tension;
        float _duckFactor = 1f;
        float _duckTarget = 1f;
        float _duckHold;
        float _musicVolume = DefaultMusicVolume;

        public MusicState(
            float crossfadeDuration = DefaultCrossfadeDuration,
            float baseVolume = DefaultBaseVolume,
            float musicVolume = DefaultMusicVolume)
        {
            _crossfadeDuration = Math.Max(0.01f, crossfadeDuration);
            _baseVolume = Math.Max(0f, baseVolume);
            _musicVolume = Clamp01(musicVolume);
            _fadeElapsed = _fadeLength = _crossfadeDuration;
        }

        public float CrossfadeDuration => _crossfadeDuration;
        public float BaseVolume => _baseVolume;

        /// <summary>Current scene biome track (returned to once a boss fight ends).</summary>
        public MusicTrack BiomeTrack { get; private set; } = MusicTrack.None;

        /// <summary>Whether an active boss fight is overriding the biome track with <see cref="MusicTrack.Boss"/>.</summary>
        public bool IsBossFight { get; private set; }

        /// <summary>The piece of this stage's boss fights: <see cref="MusicTrack.Boss"/>, in the last stage its own.</summary>
        public MusicTrack BossTrack { get; set; } = MusicTrack.Boss;

        /// <summary>Outgoing track during a crossfade, or <see cref="MusicTrack.None"/> when settled.</summary>
        public MusicTrack FromTrack { get; private set; } = MusicTrack.None;

        /// <summary>Active target track currently fading in or holding steady.</summary>
        public MusicTrack ToTrack { get; private set; } = MusicTrack.None;

        /// <summary>User music volume scale (0..1, matching <see cref="GameSettings.MusicVolume"/> / 100).</summary>
        public float MusicVolume
        {
            get => _musicVolume;
            set => _musicVolume = Clamp01(value);
        }

        /// <summary>0 at the start of a crossfade, 1 when complete.</summary>
        public float CrossfadeProgress => Math.Min(1f, Math.Max(0f, _fadeElapsed / _fadeLength));

        /// <summary>Linear weight (0..1) for <see cref="FromTrack"/> before base volume, ducking, and MusicVolume.</summary>
        public float FromWeight => FromTrack == MusicTrack.None ? 0f : 1f - CrossfadeProgress;

        /// <summary>Linear weight (0..1) for <see cref="ToTrack"/> before base volume, ducking, and MusicVolume.</summary>
        public float ToWeight => ToTrack == MusicTrack.None ? 0f : CrossfadeProgress;

        /// <summary>Current duck multiplier (1 = full music level, lower while ducked by parry or bells).</summary>
        public float DuckGain => _duckFactor;

        /// <summary>1 during play, <see cref="PausedShare"/> while paused.</summary>
        public float PauseGain => _pauseGain;

        /// <summary>How much of the tense layer is heard (0 to 1, see <see cref="TenseLayer.Weight"/>).</summary>
        public float Tension
        {
            get => _tension;
            set => _tension = Clamp01(value);
        }

        /// <summary>Final output volume of the tense layer.</summary>
        public float TenseVolume => _tension * TenseBaseVolume * _duckFactor * _pauseGain * _musicVolume;

        /// <summary>Final output volume for <see cref="FromTrack"/>.</summary>
        public float FromVolume => FromWeight * Loudness(FromTrack);

        /// <summary>Final output volume for <see cref="ToTrack"/>.</summary>
        public float ToVolume => ToWeight * Loudness(ToTrack);

        float Loudness(MusicTrack track)
        {
            float back = track == MusicTrack.Boss || track == MusicTrack.LastFight || track == MusicTrack.Wright || track == MusicTrack.Credits ? 1f : 1f - TenseStepsBack * _tension;
            return _baseVolume * back * _duckFactor * _pauseGain * _musicVolume;
        }

        /// <summary>The piece of a scene's boss fights.</summary>
        public static MusicTrack BossTrackForScene(string sceneName) => sceneName == SceneNames.OldCapital ? MusicTrack.LastFight : sceneName == SceneNames.LastSpan ? MusicTrack.Wright : MusicTrack.Boss;

        /// <summary>
        /// Every piece has three parts of the same length. Stages that share one begin it in another part, and so do their bosses: 0, 1 or 2.
        /// </summary>
        public static int PartForScene(string sceneName, bool bossFight)
        {
            switch (sceneName)
            {
                case SceneNames.LostValley:
                case SceneNames.BuriedPass:
                case SceneNames.SaltPans:
                case SceneNames.CombatArena:
                case SceneNames.OldCapital when !bossFight:
                    return 1;
                case SceneNames.Ashforge when bossFight:
                case SceneNames.Greenwood when bossFight:
                    return 1;
                case SceneNames.TideLock:
                case SceneNames.TrainingGround:
                case SceneNames.TangledMile:
                case SceneNames.LastSpan when !bossFight:
                case SceneNames.FenFerry when !bossFight:
                case SceneNames.Highmarch when bossFight:
                case SceneNames.Fenlight when bossFight:
                    return 2;
                default:
                    return 0;
            }
        }

        /// <summary>Maps a scene name to its original biome music theme.</summary>
        public static MusicTrack TrackForScene(string sceneName)
        {
            switch (sceneName)
            {
                case SceneNames.MainMenu:
                    return MusicTrack.Menu;
                case SceneNames.Awakening:
                case SceneNames.LostValley:
                case SceneNames.TrainingGround:
                case SceneNames.FenFerry: // the valley's piece, heard over the water before one sees it
                    return MusicTrack.Awakening;
                case SceneNames.Highmarch:
                case SceneNames.BuriedPass:
                case SceneNames.TangledMile: // down from the snow: the same piece, from its quiet end
                    return MusicTrack.Snow;
                case SceneNames.Ashforge:
                    return MusicTrack.Fire;
                case SceneNames.Greenwood:
                case SceneNames.CombatArena:
                    return MusicTrack.Grass;
                case SceneNames.WarFront:
                case SceneNames.SaltPans:
                case SceneNames.TideLock:
                    return MusicTrack.Coast;
                case SceneNames.Fenlight:
                case SceneNames.OldCapital:
                case SceneNames.LastSpan:
                    return MusicTrack.Dusk;
                case SceneNames.MusterGround: // the Drum Captain's drum is all the music there is
                default:
                    return MusicTrack.None;
            }
        }

        /// <summary>Sets the underlying biome track; applies immediately unless overridden by an active boss fight.</summary>
        /// <param name="fade">Seconds of the crossfade; 0: the usual.</param>
        public void SetBiomeTrack(MusicTrack track, bool immediate = false, float fade = 0f)
        {
            BiomeTrack = track;
            if (!IsBossFight)
            {
                TransitionTo(track, immediate, fade);
            }
        }

        /// <summary>Transitions into <see cref="MusicTrack.Boss"/> while <paramref name="active"/>, and back to <see cref="BiomeTrack"/> when false.</summary>
        public void SetBossFight(bool active, bool immediate = false)
        {
            if (IsBossFight == active && (!immediate || CrossfadeProgress >= 1f))
            {
                return;
            }

            IsBossFight = active;
            TransitionTo(active ? BossTrack : BiomeTrack, immediate);
        }

        /// <summary>Briefly ducks the music bed (e.g. when a luminous parry or lock bell rings).</summary>
        public void Duck(float duckFraction = 0.35f, float holdSeconds = 0.55f)
        {
            float clamped = Math.Min(0.85f, Math.Max(0f, duckFraction));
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

        /// <summary>Advances crossfade and ducking state by <paramref name="deltaTime"/> seconds; quieter while <paramref name="paused"/>.</summary>
        public void Tick(float deltaTime, bool paused = false)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            _pauseGain = MoveTowards(_pauseGain, paused ? PausedShare : 1f, deltaTime * PauseRate);
            if (_fadeElapsed < _fadeLength)
            {
                _fadeElapsed = Math.Min(_fadeLength, _fadeElapsed + deltaTime);
                if (_fadeElapsed >= _fadeLength)
                {
                    FromTrack = MusicTrack.None;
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
        }

        void TransitionTo(MusicTrack target, bool immediate, float fade = 0f)
        {
            if (target == ToTrack && (!immediate || CrossfadeProgress >= 1f))
            {
                return;
            }

            if (immediate)
            {
                FromTrack = MusicTrack.None;
                ToTrack = target;
                _fadeElapsed = _fadeLength;
                return;
            }

            _fadeLength = fade > 0f ? fade : _crossfadeDuration;

            FromTrack = ToTrack;
            ToTrack = target;
            _fadeElapsed = 0f;
        }

        static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;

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
