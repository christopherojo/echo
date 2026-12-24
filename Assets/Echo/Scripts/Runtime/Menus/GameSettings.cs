using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Echo.Menus
{
    /// <summary>
    /// The player-facing settings, as plain data. <see cref="SettingsService"/> saves, loads and applies them.
    /// Option lists and clamping live here so they can be tested without a screen.
    /// </summary>
    [Serializable]
    public sealed class GameSettings
    {
        /// <summary>Frame-rate cap choices; 0 means unlimited.</summary>
        public static readonly int[] FrameCapOptions = { 0, 30, 60, 120, 144, 240 };

        public const int VolumeStep = 10;

        public bool Fullscreen = true;

        /// <summary>0 means "use the screen's current resolution" (first launch).</summary>
        public int Width;

        public int Height;
        public bool VSync = true;
        public int FrameCap = 0;

        [Tooltip("Master volume, 0–100 in steps of 10.")]
        public int MasterVolume = 80;

        [Tooltip("Sound effects volume, 0–100 in steps of 10.")]
        public int SfxVolume = 100;

        [Tooltip("Music volume, 0–100 in steps of 10.")]
        public int MusicVolume = 70;

        [Tooltip("In co-op, automatically return after 4 s when down instead of waiting for a partner revive (D63).")]
        public bool AutoReturnOnDown;

        public GameSettings Clone() => (GameSettings)MemberwiseClone();

        /// <summary>Fixes anything out of range (e.g. a hand-edited or older saved file).</summary>
        public void Sanitize()
        {
            MasterVolume = ClampVolume(MasterVolume);
            SfxVolume = ClampVolume(SfxVolume);
            MusicVolume = ClampVolume(MusicVolume);
            if (Array.IndexOf(FrameCapOptions, FrameCap) < 0)
            {
                FrameCap = 0;
            }

            if (Width <= 0 || Height <= 0)
            {
                Width = 0;
                Height = 0;
            }
        }

        public void StepVolume(int direction)
        {
            MasterVolume = Mathf.Clamp(MasterVolume + Math.Sign(direction) * VolumeStep, 0, 100);
        }

        public void StepSfxVolume(int direction)
        {
            SfxVolume = Mathf.Clamp(SfxVolume + Math.Sign(direction) * VolumeStep, 0, 100);
        }

        public void StepMusicVolume(int direction)
        {
            MusicVolume = Mathf.Clamp(MusicVolume + Math.Sign(direction) * VolumeStep, 0, 100);
        }

        static int ClampVolume(int value) => Mathf.Clamp(Mathf.RoundToInt(value / (float)VolumeStep) * VolumeStep, 0, 100);

        public void StepFrameCap(int direction)
        {
            int index = Math.Max(0, Array.IndexOf(FrameCapOptions, FrameCap));
            FrameCap = FrameCapOptions[Wrap(index + Math.Sign(direction), FrameCapOptions.Length)];
        }

        /// <summary>Moves to the next or previous resolution in <paramref name="options"/> (sorted, from <see cref="ResolutionOptions"/>).</summary>
        public void StepResolution(int direction, IReadOnlyList<Vector2Int> options)
        {
            if (options.Count == 0)
            {
                return;
            }

            int index = NearestIndex(options, new Vector2Int(Width, Height));
            Vector2Int next = options[Wrap(index + Math.Sign(direction), options.Count)];
            Width = next.x;
            Height = next.y;
        }

        public static string FrameCapLabel(int cap) => cap == 0 ? "Unlimited" : $"{cap} fps";

        /// <summary>Distinct sizes, smallest first, always including <paramref name="current"/>.</summary>
        public static List<Vector2Int> ResolutionOptions(IEnumerable<Vector2Int> available, Vector2Int current)
        {
            return available.Append(current)
                .Where(size => size.x > 0 && size.y > 0)
                .Distinct()
                .OrderBy(size => size.x * size.y).ThenBy(size => size.x)
                .ToList();
        }

        /// <summary>Index of the option closest in pixel count to <paramref name="size"/>.</summary>
        public static int NearestIndex(IReadOnlyList<Vector2Int> options, Vector2Int size)
        {
            int best = 0;
            long bestDifference = long.MaxValue;
            for (int i = 0; i < options.Count; i++)
            {
                if (options[i] == size)
                {
                    return i;
                }

                long difference = Math.Abs((long)options[i].x * options[i].y - (long)size.x * size.y);
                if (difference < bestDifference)
                {
                    bestDifference = difference;
                    best = i;
                }
            }

            return best;
        }

        public string ToJson() => JsonUtility.ToJson(this);

        /// <summary>Parses saved settings; defaults if missing or unreadable.</summary>
        public static GameSettings FromJson(string json)
        {
            var settings = new GameSettings();
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    JsonUtility.FromJsonOverwrite(json, settings);
                }
                catch (ArgumentException)
                {
                    settings = new GameSettings();
                }
            }

            settings.Sanitize();
            return settings;
        }

        static int Wrap(int index, int count) => ((index % count) + count) % count;
    }
}
