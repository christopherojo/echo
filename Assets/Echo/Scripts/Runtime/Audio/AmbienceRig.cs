using UnityEngine;

namespace Echo.Audio
{
    /// <summary>
    /// Dual looping stereo ambient bed player with smooth 1.5 s crossfades, brief ducking during parries/bells, and
    /// calm gull one-shots in coastal scenes. Shares the scene's single camera <see cref="AudioListener"/>.
    /// </summary>
    public sealed class AmbienceRig : MonoBehaviour
    {
        const float GullVolume = 0.35f;

        readonly AmbienceState _state = new AmbienceState();
        readonly VariantPicker _gullPicker = new VariantPicker();
        AudioSource _fromSource;
        AudioSource _toSource;
        AudioSource _gullSource;
        bool _supersededByBiomeBed;

        public AmbienceState State => _state;

        void Awake()
        {
            _fromSource = CreateBedSource();
            _toSource = CreateBedSource();
            _gullSource = gameObject.AddComponent<AudioSource>();
            _gullSource.playOnAwake = false;
            _gullSource.loop = false;
            _gullSource.spatialBlend = 0f;
            _gullSource.dopplerLevel = 0f;

            SoundPlayer.RegisterAmbience(this);

            string sceneName = gameObject.scene.name;
            _state.GullsEnabled = AmbienceState.GullsForScene(sceneName);
            AmbienceBed initial = AmbienceState.BedForScene(sceneName);
            if (initial != AmbienceBed.None)
            {
                SetBed(initial, immediate: true);
            }
        }

        void OnDestroy()
        {
            SoundPlayer.UnregisterAmbience(this);
        }

        /// <summary>Crossfades to <paramref name="bed"/> over 1.5 s (or switches immediately on scene start).</summary>
        public void SetBed(AmbienceBed bed, bool immediate = false)
        {
            AmbienceBed previousTo = _state.ToBed;
            _state.SetBed(bed, immediate);
            if (immediate)
            {
                _fromSource.Stop();
                _fromSource.clip = null;
                StartClip(_toSource, bed);
            }
            else if (bed != previousTo)
            {
                // Swap sources so the currently playing bed becomes the outgoing fade-out source seamlessly.
                AudioSource temp = _fromSource;
                _fromSource = _toSource;
                _toSource = temp;
                StartClip(_toSource, bed);
            }

            ApplyVolumes();
        }

        /// <summary>Briefly lowers the ambient beds so parry and bell cues stay crisp.</summary>
        public void Duck(float duckFraction = 0.45f, float holdSeconds = 0.55f)
        {
            _state.Duck(duckFraction, holdSeconds);
        }

        /// <summary>Temporarily suppresses calm gulls after an alarm.</summary>
        public void InterruptGulls(float silenceSeconds = 20f)
        {
            _state.InterruptGulls(silenceSeconds);
        }

        void Update()
        {
            bool gullDue = _state.Tick(Time.unscaledDeltaTime);
            ApplyVolumes();

            if (_state.FromBed == AmbienceBed.None && _fromSource.isPlaying)
            {
                _fromSource.Stop();
            }

            if (gullDue)
            {
                PlayGull();
            }
        }

        /// <summary>Applies the current ambient bed weights and SFX mix volume immediately.</summary>
        public void RefreshVolume()
        {
            ApplyVolumes();
        }

        internal void SetSuperseded(bool superseded)
        {
            _supersededByBiomeBed = superseded;
            ApplyVolumes();
        }

        void ApplyVolumes()
        {
            float sfx = _supersededByBiomeBed ? 0f : SoundPlayer.SfxVolume;
            if (_fromSource != null)
            {
                _fromSource.volume = _state.FromVolume * sfx;
            }

            if (_toSource != null)
            {
                _toSource.volume = _state.ToVolume * sfx;
            }
        }

        void StartClip(AudioSource source, AmbienceBed bed)
        {
            AudioLibrary library = AudioLibrary.Load();
            AudioClip clip = library != null ? library.BedClip(bed) : null;
            if (clip == null)
            {
                source.Stop();
                source.clip = null;
                return;
            }

            if (source.clip != clip)
            {
                source.clip = clip;
            }

            if (!source.isPlaying)
            {
                source.Play();
            }
        }

        void PlayGull()
        {
            AudioLibrary library = AudioLibrary.Load();
            if (library == null)
            {
                return;
            }

            AudioClip clip = library.Gull(_gullPicker.Next(2));
            if (clip == null)
            {
                return;
            }

            _gullSource.clip = clip;
            _gullSource.volume = GullVolume * SoundPlayer.SfxVolume;
            _gullSource.pitch = 1f + Random.Range(-0.04f, 0.04f);
            _gullSource.panStereo = Random.Range(-0.55f, 0.55f);
            _gullSource.Play();
        }

        AudioSource CreateBedSource()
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
