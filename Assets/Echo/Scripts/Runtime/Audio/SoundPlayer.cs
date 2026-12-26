using System;
using System.Collections.Generic;
using Echo.Menus;
using UnityEngine;

namespace Echo.Audio
{
    /// <summary>
    /// Scene-level pooled sound-effect player using Unity's built-in <see cref="AudioSource"/>.
    /// Shares the scene's single camera <see cref="AudioListener"/> (never adds one), uses unscaled time so hit-stop
    /// never pitch-warps bells or parries, applies mild screen-X stereo panning, scales by the player's SFX volume
    /// setting, and throttles duplicate co-op triggers through <see cref="CueLimiter"/>.
    /// A sound with several takes never plays the same one twice running; when too much plays at once, the least important makes room
    /// (<see cref="SoundRank"/>), and at big moments the rest steps back (<see cref="StepAside"/>). The numbers are in <see cref="SoundMix"/>.
    /// </summary>
    public sealed class SoundPlayer : MonoBehaviour
    {
        const int PoolSize = 24;
        const float MaxPan = 0.65f;

        static SoundPlayer _current;
        static AmbienceRig _ambience;
        static AmbientBedRig _biomeAmbience;
        static MusicRig _music;
        static float _sfxVolume = 1f;
        static float _musicVolume = MusicState.DefaultMusicVolume;

        /// <summary>It looks for somebody who listens this often until it has found them (s).</summary>
        const float LookForListener = 0.5f;

        readonly Dictionary<int, VariantPicker> _pickers = new Dictionary<int, VariantPicker>();
        readonly DuckCurve _musicDuck = new DuckCurve();
        readonly DuckCurve _soundsDuck = new DuckCurve();
        SoundMix _mix;
        CueLimiter _limiter;
        AudioSource[] _sources;
        VoiceSlot[] _voices;
        float[] _slotBaseVolumes;
        float[] _fades;
        int[] _tokens;
        int[] _cueIds;
        int _nextToken;
        float _lookIn;
        bool _limited;

        public static AudioLibrary Library => AudioLibrary.Load();
        public static float SfxVolume => _sfxVolume;
        public static float MusicVolume => _musicVolume;

        /// <summary>What the big moments leave of the music (1: all of it). See <see cref="StepAside"/>.</summary>
        public static float MusicLeft => _current != null ? _current._musicDuck.Gain : 1f;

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
            AudioLibrary library = Library;
            _mix = library != null && library.Mix != null ? library.Mix : ScriptableObject.CreateInstance<SoundMix>();
            _limiter = new CueLimiter(defaultCooldown: 0.04f, maxVoicesPerCue: _mix.VoicesPerSound);
            _sources = new AudioSource[PoolSize];
            _voices = new VoiceSlot[PoolSize];
            _fades = new float[PoolSize];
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

        void Update()
        {
            float deltaTime = Time.unscaledDeltaTime;
            _musicDuck.Tick(deltaTime);
            _soundsDuck.Tick(deltaTime);
            for (int i = 0; i < PoolSize; i++)
            {
                _voices[i].Plays = _sources[i].isPlaying;
                if (_voices[i].Plays && _fades[i] < 1f)
                {
                    _fades[i] -= _mix.GiveWay > 0f ? deltaTime / _mix.GiveWay : 1f;
                    if (_fades[i] <= 0f)
                    {
                        _sources[i].Stop();
                        _voices[i].Plays = false;
                    }
                }
            }

            RefreshActiveVolumes();
            LookAtListener(deltaTime);
        }

        void LookAtListener(float deltaTime)
        {
            _lookIn -= deltaTime;
            if (_limited || _lookIn > 0f)
            {
                return;
            }

            _lookIn = LookForListener;
            AudioListener listener = FindAnyObjectByType<AudioListener>();
            if (listener == null)
            {
                return;
            }

            _limited = true;
            if (!listener.TryGetComponent(out MasterLimiter _))
            {
                listener.gameObject.AddComponent<MasterLimiter>().Use(_mix);
            }
        }

        void OnDestroy()
        {
            if (_current == this)
            {
                _current = null;
            }
        }

        /// <summary>Plays a clip selected from the loaded <see cref="AudioLibrary"/>; safely no-ops if missing.</summary>
        /// <param name="rank">How much it matters. A boss's warning makes the rest step back by itself.</param>
        /// <param name="pitch">1: as recorded; for a sound that climbs from one step to the next.</param>
        public static SoundHandle PlayCue(
            Func<AudioLibrary, AudioClip> selector,
            float volume = 1f,
            float pitchJitter = 0.03f,
            float cooldown = 0.04f,
            Vector3? worldPos = null,
            bool duckAmbience = false,
            SoundRank rank = SoundRank.Usual,
            float pitch = 1f)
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
            SoundHandle handle = Play(clip, volume, pitchJitter, cooldown, worldPos, rank, pitch);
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
            Vector3? worldPos = null,
            SoundRank rank = SoundRank.Usual,
            float pitch = 1f)
        {
            if (!Application.isPlaying || clip == null)
            {
                return default;
            }

            SoundPlayer player = EnsureCurrent();
            return player != null ? player.PlayInternal(clip, volume, pitchJitter, cooldown, worldPos, rank, pitch) : default;
        }

        /// <summary>For a big moment music and lesser sounds step back and come again, as far and as long as <see cref="SoundMix"/> says.</summary>
        public static void StepAside(SoundMoment moment)
        {
            if (_current != null && _current._mix != null)
            {
                _current._musicDuck.Press(_current._mix.Music(moment));
                _current._soundsDuck.Press(_current._mix.Sounds(moment));
            }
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

        /// <summary>Somebody woke in the fog and stands: the wind dies down and the Awakening's own music comes in.</summary>
        public static void EndWaking()
        {
            if (_music != null)
            {
                _music.EndWaking();
            }
        }

        /// <summary>The journey is over: the stage's music and the air of the place go silent within this time (s) and don't come back.</summary>
        public static void ClearForCredits(float fade)
        {
            if (_music != null)
            {
                _music.ClearForCredits(fade);
            }

            if (_ambience != null)
            {
                _ambience.SetBed(AmbienceBed.None);
                _ambience.InterruptGulls(600f);
            }

            if (_biomeAmbience != null && _biomeAmbience.Logic != null)
            {
                _biomeAmbience.Logic.IsOver = true;
            }
        }

        /// <summary>The credits' own piece, from its first note.</summary>
        public static void PlayCredits()
        {
            if (_music != null)
            {
                _music.SetBiomeTrack(MusicTrack.Credits, immediate: true);
            }
        }

        /// <summary>Somebody leaves the credits before their music is over.</summary>
        public static void EndCredits(float fade)
        {
            if (_music != null)
            {
                _music.SetBiomeTrack(MusicTrack.None, fade: fade);
            }
        }

        /// <summary>How much of the waking's fog lies over the scene (see <see cref="AmbientBedRig.SetFog"/>).</summary>
        internal static void SetFog(float share)
        {
            if (_biomeAmbience != null)
            {
                _biomeAmbience.SetFog(share);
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

        SoundHandle PlayInternal(AudioClip clip, float volume, float pitchJitter, float cooldown, Vector3? worldPos, SoundRank rank, float pitch)
        {
            int cueId = clip.GetInstanceID();
            float now = Time.unscaledTime;
            if (_limiter.IsCooling(cueId, now, cooldown))
            {
                return default;
            }

            if (_limiter.ActiveVoices(cueId, now) >= _mix.VoicesPerSound)
            {
                // Never silence instead of a blow: the oldest of its kind goes, which is all but over anyway.
                GiveWay(cueId);
                _limiter.Release(cueId, now);
            }

            int slot = VoiceChooser.Choose(_voices, rank);
            AudioClip take = Take(clip, cueId, out bool several);
            if (slot < 0 || !_limiter.TryAcquire(cueId, now, take.length, cooldown))
            {
                return default;
            }

            AudioSource source = _sources[slot];
            if (_voices[slot].Plays && _cueIds[slot] != 0)
            {
                _limiter.Release(_cueIds[slot], now);
            }

            int token = ++_nextToken;
            _tokens[slot] = token;
            _cueIds[slot] = cueId;
            _fades[slot] = 1f;
            _voices[slot] = new VoiceSlot { Plays = true, Rank = rank, Since = now };

            float spread = several ? Mathf.Max(pitchJitter, _mix.PitchSpread) : pitchJitter;
            float quieter = several && rank < SoundRank.Warning ? UnityEngine.Random.Range(0f, _mix.VolumeSpread) : 0f;
            if (rank == SoundRank.BossWarning)
            {
                StepAside(SoundMoment.BossWarning);
            }

            source.Stop();
            source.clip = take;
            _slotBaseVolumes[slot] = Mathf.Clamp01(volume) * (1f - quieter);
            source.volume = VolumeOf(slot);
            source.pitch = pitch * (spread > 0f ? 1f + UnityEngine.Random.Range(-spread, spread) : 1f);
            source.panStereo = PanFor(worldPos);
            source.Play();

            return new SoundHandle(this, slot, token);
        }

        /// <summary>One of the takes of a sound, not the one that was heard last.</summary>
        AudioClip Take(AudioClip clip, int cueId, out bool several)
        {
            AudioLibrary library = Library;
            AudioClip[] takes = library != null ? library.TakesOf(clip) : null;
            several = takes != null && takes.Length > 1;
            if (!several)
            {
                return clip;
            }

            if (!_pickers.TryGetValue(cueId, out VariantPicker picker))
            {
                _pickers[cueId] = picker = new VariantPicker();
            }

            return takes[picker.Next(takes.Length)];
        }

        void GiveWay(int cueId)
        {
            int oldest = -1;
            for (int i = 0; i < PoolSize; i++)
            {
                if (_cueIds[i] == cueId && _voices[i].Plays && _fades[i] >= 1f && (oldest < 0 || _voices[i].Since < _voices[oldest].Since))
                {
                    oldest = i;
                }
            }

            if (oldest >= 0)
            {
                // Fades from the next frame on; its own token is gone, so nobody stops the wrong sound.
                _fades[oldest] = 0.999f;
                _tokens[oldest] = 0;
                _cueIds[oldest] = 0;
                _voices[oldest].Rank = SoundRank.Small;
            }
        }

        float VolumeOf(int slot)
        {
            float left = _voices[slot].Rank < SoundRank.Player ? _soundsDuck.Gain : 1f;
            return Mathf.Clamp01(_slotBaseVolumes[slot] * _sfxVolume * _mix.SoundLevel * left * Mathf.Clamp01(_fades[slot]));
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
                    _sources[i].volume = VolumeOf(i);
                }
            }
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
            _voices[slot].Plays = false;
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
