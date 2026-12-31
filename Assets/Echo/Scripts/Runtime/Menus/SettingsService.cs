using System.Collections.Generic;
using System.Linq;
using Echo.Audio;
using Echo.Session;
using UnityEngine;

namespace Echo.Menus
{
    /// <summary>Loads the saved settings at startup, applies them, and saves changes (PlayerPrefs).</summary>
    public static class SettingsService
    {
        /// <summary>Automated runs keep their own, so they neither play with nor change what the people at this machine have set.</summary>
        public static string PrefsKey => Application.isBatchMode ? "Echo.Settings.Automated" : "Echo.Settings";

        static GameSettings _current;

        public static GameSettings Current => _current ??= Load();

        public static GameSettings Load() => GameSettings.FromJson(PlayerPrefs.GetString(PrefsKey, string.Empty));

        /// <summary>Applies and saves <paramref name="settings"/>.</summary>
        public static void Set(GameSettings settings)
        {
            settings.Sanitize();
            GameSettings before = Current;
            _current = settings.Clone();
            Apply(_current);
            PlayerPrefs.SetString(PrefsKey, _current.ToJson());
            PlayerPrefs.Save();
            if (before.CloakOne != _current.CloakOne || before.CloakTwo != _current.CloakTwo)
            {
                CloakColours.Tell();
            }
        }

        /// <summary>Changes only something of what is set now.</summary>
        public static void Change(System.Action<GameSettings> edit)
        {
            GameSettings settings = Current.Clone();
            edit(settings);
            Set(settings);
        }

        public static void Apply(GameSettings settings)
        {
            AudioListener.volume = settings.MasterVolume / 100f;
            SoundPlayer.SetMixVolumes(settings.SfxVolume / 100f, settings.MusicVolume / 100f);
            Difficulty.Level = (DifficultyLevel)settings.Difficulty;
            Difficulty.DryWells = settings.DryWells;
            OwnButtons.Set(settings.Buttons);
            LastInput.Hints = (ButtonHints)settings.Hints;
            QualitySettings.vSyncCount = settings.VSync ? 1 : 0;
            Application.targetFrameRate = settings.FrameCap == 0 ? -1 : settings.FrameCap;
            if (!Application.isEditor && !Application.isBatchMode)
            {
                FullScreenMode mode = settings.Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
                Vector2Int size = settings.Width > 0 ? new Vector2Int(settings.Width, settings.Height) : CurrentSize();
                Screen.SetResolution(size.x, size.y, mode);
            }
        }

        /// <summary>Resolutions the monitor supports (plus the current one), smallest first.</summary>
        public static List<Vector2Int> ResolutionOptions()
        {
            return GameSettings.ResolutionOptions(Screen.resolutions.Select(r => new Vector2Int(r.width, r.height)), CurrentSize());
        }

        public static Vector2Int CurrentSize() => new Vector2Int(Screen.width, Screen.height);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void ApplySavedSettings()
        {
            _current = Load();
            Apply(_current);
        }
    }
}
