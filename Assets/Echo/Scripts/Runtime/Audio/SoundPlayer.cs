using System;
using Echo.Menus;
using UnityEngine;

namespace Echo.Audio
{
    /// <summary>
    /// Scene-level pooled sound-effect player using Unity's built-in <see cref="AudioSource"/>.
    /// Shares the scene's single camera <see cref="AudioListener"/> (never adds one), uses unscaled time so hit-stop
    /// never pitch-warps bells or parries, applies mild screen-X stereo panning, scales by the player's SFX volume
    /// setting, and throttles duplicate co-op triggers through <see cref="CueLimiter"/>.
    /// </summary>
    public sealed class SoundPlayer : MonoBehaviour
    {
        const int PoolSize = 16;
        const float MaxPan = 0.65f;

        static SoundPlayer _current;
        static AmbienceRig _ambience;
        static AmbientBedRig _biomeAmbience;
        static MusicRig _music;
        static float _sfxVolume = 1f;
        static float _musicVolume = MusicState.DefaultMusicVolume;

        readonly CueLimiter _limiter = new CueLimiter(defaultCooldown: 0.04f, maxVoicesPerCue: 2);
        AudioSource[] _sources;
        float[] _slotBaseVolumes;
        int[] _tokens;
        int[] _cueIds;
        int _nextSlot;
        int _nextToken;

        public static AudioLibrary Library => AudioLibrary.Load();
        public static float SfxVolume => _sfxVolume;
        public static float MusicVolume => _musicVolume;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _current = null;
            _ambience = null;
            _biomeAmbience = null;
            _music = null;
            _sfxVolume = 1f;
            _musicVolume = MusicState.DefaultMusicVolume;
        }

        /// <summary>Ensures the scene host has <see cref="SoundPlayer"/>, <see cref="AmbienceRig"/>, and <see cref="MusicRig"/>.</summary>
        public static SoundPlayer Attach(GameObject host)
        {
            if (host == null)
            {
                return null;
            }

            GameSettings settings = SettingsService.Current;
            SetMixVolumes(settings.SfxVolume / 100f, settings.MusicVolume / 100f);

            if (!host.TryGetComponent(out SoundPlayer player))
            {
                player = host.AddComponent<SoundPlayer>();
            }

            if (!host.TryGetComponent(out AmbienceRig rig))
            {
                rig = host.AddComponent<AmbienceRig>();
            }

            if (!host.TryGetComponent(out MusicRig music))
            {
                music = host.AddComponent<MusicRig>();
            }

            _current = player;
            _ambience = rig;
            _music = music;
            return player;
        }

        /// <summary>Updates separate SFX and Music mix scales (0..1) across active scene audio rigs.</summary>
        public static void SetMixVolumes(float sfxVolume, float musicVolume)
        {
            _sfxVolume = Mathf.Clamp01(sfxVolume);
            _musicVolume = Mathf.Clamp01(musicVolume);

            if (_current != null)
            {
                _current.RefreshActiveVolumes();
            }

            if (_ambience != null)
            {
                _ambience.RefreshVolume();
            }

            if (_biomeAmbience != null)
            {
                _biomeAmbience.RefreshVolume();
            }

            if (_music != null)
            {
                _music.SetMusicVolume(_musicVolume);
            }
        }

        internal static void RegisterAmbience(AmbienceRig rig)
        {
            _ambience = rig;
            if (_ambience != null && _biomeAmbience != null && _biomeAmbience.IsBedActive)
            {
                _ambience.SetSuperseded(true);
            }
        }

        internal static void UnregisterAmbience(AmbienceRig rig)
        {
            if (_ambience == rig)
            {
                _ambience = null;
            }
        }

        internal static void RegisterBiomeAmbience(AmbientBedRig rig)
        {
            _biomeAmbience = rig;
            bool active = _biomeAmbience != null && _biomeAmbience.IsBedActive;
            if (_ambience != null)
            {
                _ambience.SetSuperseded(active);
            }

            if (_biomeAmbience != null)
            {
                _biomeAmbience.RefreshVolume();
            }
        }

        internal static void UnregisterBiomeAmbience(AmbientBedRig rig)
        {
            if (_biomeAmbience == rig)
            {
                _biomeAmbience = null;
                if (_ambience != null)
                {
                    _ambience.SetSuperseded(false);
                }
            }
        }

        internal static void RegisterMusic(MusicRig rig)
        {
            _music = rig;
            if (rig != null)
            {
                rig.SetMusicVolume(_musicVolume);
            }
        }

        internal static void UnregisterMusic(MusicRig rig)
        {
            if (_music == rig)
            {
                _music = null;
            }
        }

        void Awake()
        {
            _sources = new AudioSource[PoolSize];
            _slotBaseVolumes = new float[PoolSize];
            _tokens = new int[PoolSize];
            _cueIds = new int[PoolSize];
            for (int i = 0; i < PoolSize; i++)
            {
                AudioSource source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = 0f;
                source.dopplerLevel = 0f;
                _sources[i] = source;
            }

            _current = this;
        }

        void OnDestroy()
        {
            if (_current == this)
            {
                _current = null;
            }
        }

        /// <summary>Plays a clip selected from the loaded <see cref="AudioLibrary"/>; safely no-ops if missing.</summary>
        public static SoundHandle PlayCue(
            Func<AudioLibrary, AudioClip> selector,
            float volume = 1f,
            float pitchJitter = 0.03f,
            float cooldown = 0.04f,
            Vector3? worldPos = null,
            bool duckAmbience = false)
        {
            if (!Application.isPlaying || selector == null)
            {
                return default;
            }

            AudioLibrary library = Library;
            if (library == null)
            {
                return default;
            }

            AudioClip clip = selector(library);
            SoundHandle handle = Play(clip, volume, pitchJitter, cooldown, worldPos);
            if (duckAmbience && handle.IsPlaying)
            {
                DuckAmbience();
            }

            return handle;
        }

        /// <summary>Plays <paramref name="clip"/> through the active scene's pool; safely no-ops when null.</summary>
        public static SoundHandle Play(
            AudioClip clip,
            float volume = 1f,
            float pitchJitter = 0.03f,
            float cooldown = 0.04f,
            Vector3? worldPos = null)
        {
            if (!Application.isPlaying || clip == null)
            {
                return default;
            }

            SoundPlayer player = EnsureCurrent();
            return player != null ? player.PlayInternal(clip, volume, pitchJitter, cooldown, worldPos) : default;
        }

        /// <summary>Briefly ducks the active scene's ambient bed and music (e.g. for parries and bells).</summary>
        public static void DuckAmbience(float duckFraction = 0.45f, float holdSeconds = 0.55f)
        {
            if (_ambience != null)
            {
                _ambience.Duck(duckFraction, holdSeconds);
            }

            if (_biomeAmbience != null)
            {
                _biomeAmbience.Duck(duckFraction, holdSeconds);
            }

            if (_music != null)
            {
                _music.Duck(duckFraction * 0.75f, holdSeconds);
            }
        }

        /// <summary>Suppresses calm gull calls for a while (e.g. after the sentry alarm).</summary>
        public static void InterruptGulls(float silenceSeconds = 20f)
        {
            if (_ambience != null)
            {
                _ambience.InterruptGulls(silenceSeconds);
            }
        }

        /// <summary>Crossfades the active scene's ambient bed to <paramref name="bed"/>.</summary>
        public static void SetAmbienceBed(AmbienceBed bed)
        {
            if (_ambience != null)
            {
                _ambience.SetBed(bed);
            }
        }

        static SoundPlayer EnsureCurrent()
        {
            if (_current != null)
            {
                return _current;
            }

            var host = new GameObject("Sound Player");
            return host.AddComponent<SoundPlayer>();
        }

        SoundHandle PlayInternal(AudioClip clip, float volume, float pitchJitter, float cooldown, Vector3? worldPos)
        {
            int cueId = clip.GetInstanceID();
            float now = Time.unscaledTime;
            if (!_limiter.TryAcquire(cueId, now, clip.length, cooldown))
            {
                return default;
            }

            int slot = PickSlot();
            AudioSource source = _sources[slot];
            int token = ++_nextToken;
            _tokens[slot] = token;
            _cueIds[slot] = cueId;

            source.Stop();
            source.clip = clip;
            _slotBaseVolumes[slot] = Mathf.Clamp01(volume);
            source.volume = Mathf.Clamp01(_slotBaseVolumes[slot] * _sfxVolume);
            source.pitch = pitchJitter > 0f ? 1f + UnityEngine.Random.Range(-pitchJitter, pitchJitter) : 1f;
            source.panStereo = PanFor(worldPos);
            source.Play();

            return new SoundHandle(this, slot, token);
        }

        void RefreshActiveVolumes()
        {
            if (_sources == null || _slotBaseVolumes == null)
            {
                return;
            }

            for (int i = 0; i < _sources.Length; i++)
            {
                if (_sources[i] != null && _sources[i].isPlaying)
                {
                    _sources[i].volume = Mathf.Clamp01(_slotBaseVolumes[i] * _sfxVolume);
                }
            }
        }

        int PickSlot()
        {
            for (int i = 0; i < PoolSize; i++)
            {
                int index = (_nextSlot + i) % PoolSize;
                if (!_sources[index].isPlaying)
                {
                    _nextSlot = (index + 1) % PoolSize;
                    return index;
                }
            }

            int stolen = _nextSlot;
            _nextSlot = (_nextSlot + 1) % PoolSize;
            return stolen;
        }

        internal bool IsSlotPlaying(int slot, int token)
        {
            return _sources != null
                && slot >= 0
                && slot < _sources.Length
                && _tokens[slot] == token
                && _sources[slot].isPlaying;
        }

        internal void StopSlot(int slot, int token)
        {
            if (_sources == null || slot < 0 || slot >= _sources.Length || _tokens[slot] != token)
            {
                return;
            }

            _sources[slot].Stop();
            _tokens[slot] = 0;
            _limiter.Release(_cueIds[slot], Time.unscaledTime);
            _cueIds[slot] = 0;
        }

        static float PanFor(Vector3? worldPos)
        {
            if (!worldPos.HasValue)
            {
                return 0f;
            }

            Camera view = Camera.main;
            if (view == null)
            {
                return 0f;
            }

            Vector3 viewport = view.WorldToViewportPoint(worldPos.Value);
            return Mathf.Clamp((viewport.x - 0.5f) * 1.1f, -MaxPan, MaxPan);
        }
    }
}
