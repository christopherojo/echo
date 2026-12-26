using Echo.Menus;
using Echo.Session;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.Audio
{
    /// <summary>
    /// Self-attaching looping stereo biome ambience player attached automatically by <see cref="Echo.UI.SceneFadeIn"/>.
    /// Fades in smoothly over ~1.2 s on scene load at a subtle bed level (~0.16) scaled by the player's SFX volume,
    /// smoothly ducks/mutes while <see cref="GamePause.IsPaused"/> is true, and requires zero scene edits.
    /// </summary>
    public sealed class AmbientBedRig : MonoBehaviour
    {
        AmbientBedLogic _logic;
        AudioSource _source;
        AudioSource _wind;

        public AmbientBedLogic Logic => _logic;
        public BiomeAmbienceKind Kind => _logic != null ? _logic.Kind : BiomeAmbienceKind.None;
        public bool IsBedActive => _logic != null && _logic.HasBed && _source != null && _source.clip != null;

        /// <summary>Ensures a single <see cref="AmbientBedRig"/> lives on <paramref name="host"/>.</summary>
        public static AmbientBedRig Attach(GameObject host)
        {
            if (host == null)
            {
                return null;
            }

            if (!host.TryGetComponent(out AmbientBedRig rig))
            {
                rig = host.AddComponent<AmbientBedRig>();
            }

            return rig;
        }

        void Awake()
        {
            Scene scene = gameObject.scene;
            string sceneName = scene.IsValid() && !string.IsNullOrEmpty(scene.name)
                ? scene.name
                : SceneManager.GetActiveScene().name;

            BiomeAmbienceKind kind = AmbientBedLogic.ForScene(sceneName);
            _logic = new AmbientBedLogic(kind);

            if (!_logic.HasBed)
            {
                return;
            }

            AudioLibrary library = AudioLibrary.Load();
            AudioClip clip = library != null ? library.BiomeAmbienceClip(kind) : null;
            if (clip == null)
            {
                return;
            }

            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = true;
            _source.spatialBlend = 0f;
            _source.dopplerLevel = 0f;
            _source.clip = clip;
            _source.volume = 0f;
            _source.Play();

            SoundPlayer.RegisterBiomeAmbience(this);
        }

        void OnDisable()
        {
            SoundPlayer.UnregisterBiomeAmbience(this);
            if (_source != null && _source.isPlaying)
            {
                _source.Stop();
            }

            if (_wind != null)
            {
                _wind.Stop();
            }
        }

        void OnDestroy()
        {
            SoundPlayer.UnregisterBiomeAmbience(this);
        }

        /// <summary>Briefly ducks the biome ambience bed during parries or bell rings.</summary>
        public void Duck(float duckFraction = 0.45f, float holdSeconds = 0.55f)
        {
            _logic?.Duck(duckFraction, holdSeconds);
        }

        /// <summary>How much of the waking's fog lies over the scene (0 to 1); its wind plays only while there is any.</summary>
        public void SetFog(float share)
        {
            AudioLibrary library = AudioLibrary.Load();
            if (_source == null || _logic.Fog == share || library == null || library.AmbienceFogWind == null)
            {
                return;
            }

            _logic.Fog = share;
            if (_wind == null && share > 0f)
            {
                _wind = gameObject.AddComponent<AudioSource>();
                _wind.playOnAwake = false;
                _wind.loop = true;
                _wind.spatialBlend = 0f;
                _wind.dopplerLevel = 0f;
                _wind.volume = 0f;
                _wind.clip = library.AmbienceFogWind;
                _wind.Play();
            }
            else if (_wind != null && share <= 0f)
            {
                Destroy(_wind);
                _wind = null;
            }

            RefreshVolume();
        }

        /// <summary>Applies the current fade, pause, duck, and Settings mix volume immediately.</summary>
        public void RefreshVolume()
        {
            if (_source == null || _logic == null)
            {
                return;
            }

            float userScale = Application.isPlaying
                ? SoundPlayer.SfxVolume
                : SettingsService.Current.SfxVolume / 100f;
            _source.volume = _logic.ComputeVolume(userScale);
            if (_wind != null)
            {
                _wind.volume = _logic.ComputeFogVolume(userScale);
            }
        }

        void Update()
        {
            if (_source == null || _logic == null)
            {
                return;
            }

            _logic.Tick(Time.unscaledDeltaTime, GamePause.IsPaused);
            RefreshVolume();
        }
    }
}
