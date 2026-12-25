using Echo.Bosses;
using Echo.Menus;
using UnityEngine;

namespace Echo.Audio
{
    /// <summary>
    /// Dual looping stereo music player attached automatically by <see cref="SoundPlayer.Attach"/>.
    /// Plays the active scene's original biome theme, crossfades seamlessly into <see cref="MusicTrack.Boss"/> over
    /// 1.8 s when a boss fight starts (<see cref="BossGround.FightStarted"/>), and glides back to the biome music
    /// once the boss falls or the party resets (<see cref="BossGround.FightEnded"/>).
    /// </summary>
    public sealed class MusicRig : MonoBehaviour
    {
        readonly MusicState _state = new MusicState();
        AudioSource _fromSource;
        AudioSource _toSource;

        public MusicState State => _state;

        void Awake()
        {
            _fromSource = CreateMusicSource();
            _toSource = CreateMusicSource();

            _state.MusicVolume = SettingsService.Current.MusicVolume / 100f;
            SoundPlayer.RegisterMusic(this);

            MusicTrack initial = MusicState.TrackForScene(gameObject.scene.name);
            if (initial != MusicTrack.None)
            {
                SetBiomeTrack(initial, immediate: true);
            }
        }

        void OnEnable()
        {
            BossGround.FightStarted += OnBossFightStarted;
            BossGround.FightEnded += OnBossFightEnded;
        }

        void OnDisable()
        {
            BossGround.FightStarted -= OnBossFightStarted;
            BossGround.FightEnded -= OnBossFightEnded;
        }

        void OnDestroy()
        {
            SoundPlayer.UnregisterMusic(this);
        }

        /// <summary>Sets the scene's underlying biome theme.</summary>
        public void SetBiomeTrack(MusicTrack track, bool immediate = false)
        {
            MusicTrack previousTo = _state.ToTrack;
            _state.SetBiomeTrack(track, immediate);
            SyncSources(previousTo, immediate);
        }

        /// <summary>Toggles boss music override with a smooth 1.8 s crossfade.</summary>
        public void SetBossFight(bool active, bool immediate = false)
        {
            MusicTrack previousTo = _state.ToTrack;
            _state.SetBossFight(active, immediate);
            SyncSources(previousTo, immediate);
        }

        /// <summary>Updates the user Music volume scale (0..1) and applies immediately.</summary>
        public void SetMusicVolume(float volume)
        {
            _state.MusicVolume = volume;
            ApplyVolumes();
        }

        /// <summary>Briefly ducks the music bed so parries and lock bells cut through cleanly.</summary>
        public void Duck(float duckFraction = 0.35f, float holdSeconds = 0.55f)
        {
            _state.Duck(duckFraction, holdSeconds);
        }

        void OnBossFightStarted()
        {
            SetBossFight(true);
        }

        void OnBossFightEnded()
        {
            SetBossFight(false);
        }

        void Update()
        {
            _state.Tick(Time.unscaledDeltaTime);
            ApplyVolumes();

            if (_state.FromTrack == MusicTrack.None && _fromSource.isPlaying)
            {
                _fromSource.Stop();
            }
        }

        void SyncSources(MusicTrack previousTo, bool immediate)
        {
            MusicTrack nextTo = _state.ToTrack;
            if (immediate)
            {
                _fromSource.Stop();
                _fromSource.clip = null;
                StartClip(_toSource, nextTo);
            }
            else if (nextTo != previousTo)
            {
                AudioSource temp = _fromSource;
                _fromSource = _toSource;
                _toSource = temp;
                StartClip(_toSource, nextTo);
            }

            ApplyVolumes();
        }

        void ApplyVolumes()
        {
            if (_fromSource != null)
            {
                _fromSource.volume = _state.FromVolume;
            }

            if (_toSource != null)
            {
                _toSource.volume = _state.ToVolume;
            }
        }

        void StartClip(AudioSource source, MusicTrack track)
        {
            AudioLibrary library = AudioLibrary.Load();
            AudioClip clip = library != null ? library.MusicClip(track) : null;
            if (clip == null)
            {
                source.Stop();
                source.clip = null;
                return;
            }

            if (source.clip != clip)
            {
                source.clip = clip;
                source.time = 0f;
            }

            if (!source.isPlaying)
            {
                source.Play();
            }
        }

        AudioSource CreateMusicSource()
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            source.volume = 0f;
            return source;
        }
    }
}
