using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Session;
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

        /// <summary>How strongly the camera shakes, in percent of how it was made.</summary>
        public static readonly int[] ShakeOptions = { 0, 50, 100 };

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

        [Tooltip("The cloak of player 1, one of CloakColours.")]
        public int CloakOne;

        [Tooltip("The cloak of player 2; never the same as player 1's.")]
        public int CloakTwo = 1;

        [Tooltip("The cloak of player 3; never the same as another's.")]
        public int CloakThree = 3;

        [Tooltip("The cloak of player 4; never the same as another's.")]
        public int CloakFour = 2;

        [Tooltip("How hard the fights are, a DifficultyLevel.")]
        public int Difficulty = (int)DifficultyLevel.AsMany;

        [Tooltip("How much health falls from enemies, one of HealthShares.")]
        public int HealthFromFoes = 2;

        [Tooltip("How often a crate has something in it, one of CrateIntervals.")]
        public int CrateLuck = 1;

        [Tooltip("The wells before the bosses neither heal nor fill flasks. With Impossible they never do.")]
        public bool DryWells;

        [Tooltip("The keys the players have chosen, in the order of GameButton; empty: the usual ones.")]
        public string[] Keys = Array.Empty<string>();

        [Tooltip("The same for the first player's pad.")]
        public string[] PadButtons = Array.Empty<string>();

        [Tooltip("The same for the second player's pad; empty: as the first one's.")]
        public string[] SecondPadButtons = Array.Empty<string>();

        [Tooltip("Which buttons are drawn for whoever has the keys and a pad, one of ButtonHints.")]
        public int Hints = (int)ButtonHints.AsUsed;

        [Tooltip("How strongly the camera shakes (%), one of ShakeOptions.")]
        public int ScreenShake = 100;

        [Tooltip("Pads are felt in the hand on a hit, a parry and a heavy blow.")]
        public bool Vibration = true;

        [Tooltip("Numbers rise from whoever is hit.")]
        public bool DamageNumbers = true;

        [Tooltip("How fast the comic pages go on by themselves, one of PageSpeeds.")]
        public int Pages = UsualPages;

        /// <summary>To multiply a shake with, 0 to 1.</summary>
        public float ShakeShare => ScreenShake / 100f;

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

            ScreenShake = Nearest(ShakeOptions, ScreenShake);
            Pages = Mathf.Clamp(Pages, 0, PageSpeeds.Length - 1);
            Difficulty = Enum.IsDefined(typeof(DifficultyLevel), Difficulty) ? Difficulty : (int)(Difficulty < 0 ? DifficultyLevel.AsMany : DifficultyLevel.Impossible);
            HealthFromFoes = Mathf.Clamp(HealthFromFoes, 0, HealthShares.Length - 1);
            CrateLuck = Mathf.Clamp(CrateLuck, 0, CrateIntervals.Length - 1);
            Buttons = Buttons;
            Hints = Mathf.Clamp(Hints, 0, HintNames.Length - 1);
            CloakOne = Mathf.Clamp(CloakOne, 0, CloakColours.Count - 1);
            CloakTwo = Mathf.Clamp(CloakTwo, 0, CloakColours.Count - 1);
            if (CloakTwo == CloakOne)
            {
                CloakTwo = CloakColours.Step(CloakTwo, 1, CloakOne);
            }

            CloakThree = Mathf.Clamp(CloakThree, 0, CloakColours.Count - 1);
            CloakFour = Mathf.Clamp(CloakFour, 0, CloakColours.Count - 1);
            if (CloakThree == CloakOne || CloakThree == CloakTwo)
            {
                CloakThree = CloakColours.Step(CloakThree, 1, CloakOne, CloakTwo);
            }

            if (CloakFour == CloakOne || CloakFour == CloakTwo || CloakFour == CloakThree)
            {
                CloakFour = CloakColours.Step(CloakFour, 1, CloakOne, CloakTwo, CloakThree);
            }
        }

        public int CloakOf(int player) => (player % 4) switch { 0 => CloakOne, 1 => CloakTwo, 2 => CloakThree, _ => CloakFour };

        /// <summary>
        /// The next cloak for that player. It passes over those of the others who play; if it was somebody's who isn't there, that one
        /// gets theirs instead, so that whoever steps in later never looks like anybody else.
        /// </summary>
        /// <param name="playing">How many play now.</param>
        public void StepCloak(int player, int direction, int playing)
        {
            int before = CloakOf(player);
            var taken = new System.Collections.Generic.List<int>();
            for (int other = 0; other < Mathf.Min(playing, 4); other++)
            {
                if (other != player)
                {
                    taken.Add(CloakOf(other));
                }
            }

            int next = CloakColours.Step(before, direction, taken.ToArray());
            for (int other = 0; other < 4; other++)
            {
                if (other != player && CloakOf(other) == next)
                {
                    Wear(other, before);
                }
            }

            Wear(player, next);
        }

        void Wear(int player, int cloak)
        {
            switch (player % 4)
            {
                case 0: CloakOne = cloak; break;
                case 1: CloakTwo = cloak; break;
                case 2: CloakThree = cloak; break;
                default: CloakFour = cloak; break;
            }
        }

        /// <summary>One for each DifficultyLevel, in its order.</summary>
        static readonly string[] DifficultyNames = { "As many as play", "As for two", "Evil", "Impossible", "As for three", "As for four" };

        public string DifficultyLabel => DifficultyNames[Difficulty];

        /// <summary>Right is always harder; it stops at either end.</summary>
        public void StepDifficulty(int direction)
        {
            DifficultyLevel[] order = Session.Difficulty.Order;
            Difficulty = (int)order[Mathf.Clamp(Array.IndexOf(order, (DifficultyLevel)Difficulty) + Math.Sign(direction), 0, order.Length - 1)];
        }

        /// <summary>One for each of ButtonHints, in its order.</summary>
        static readonly string[] HintNames = { "Automatic", "Controller", "Keyboard" };

        public string HintsLabel => HintNames[Hints];

        public void StepHints(int direction) => Hints = Wrap(Hints + Math.Sign(direction), HintNames.Length);

        const int UsualPages = 2;
        static readonly float[] PageSpeeds = { 0f, 0.6f, 1f, 1.5f, 2.25f };
        static readonly string[] PageNames = { "By hand", "Slow", "Usual", "Fast", "Very fast" };

        /// <summary>How fast the comic pages go on, 1 as they were made; 0: only when somebody presses.</summary>
        public float PageSpeed => PageSpeeds[Pages];
        public string PagesLabel => PageNames[Pages];

        /// <summary>Right is always faster; it stops at either end.</summary>
        public void StepPages(int direction) => Pages = Mathf.Clamp(Pages + Math.Sign(direction), 0, PageSpeeds.Length - 1);

        static readonly float[] HealthShares = { 0f, 0.5f, 1f, 2.5f };
        static readonly string[] HealthNames = { "None", "Little", "Usual", "Plenty" };

        /// <summary>One crate in so many gives something.</summary>
        static readonly int[] CrateIntervals = { 30, 15, 8, 4 };
        static readonly string[] CrateNames = { "Rarely", "Usual", "Often", "Very often" };

        /// <summary>To multiply the chance of health from an enemy with.</summary>
        public float HealthShare => HealthShares[HealthFromFoes];
        public string HealthLabel => HealthNames[HealthFromFoes];
        public int CrateInterval => CrateIntervals[CrateLuck];
        public string CrateLabel => CrateNames[CrateLuck];

        /// <summary>Right is always more; both stop at either end.</summary>
        public void StepHealthFromFoes(int direction) => HealthFromFoes = Mathf.Clamp(HealthFromFoes + Math.Sign(direction), 0, HealthShares.Length - 1);

        public void StepCrateLuck(int direction) => CrateLuck = Mathf.Clamp(CrateLuck + Math.Sign(direction), 0, CrateIntervals.Length - 1);

        /// <summary>Whether nothing heals before a boss. Impossible decides that by itself.</summary>
        public string DryWellsLabel => IsImpossible ? "On (Impossible)" : DryWells ? "On" : "Off";

        /// <summary>With Impossible there is nothing to choose, and what was chosen for the others stays.</summary>
        public void SwitchDryWells() => DryWells = IsImpossible ? DryWells : !DryWells;

        bool IsImpossible => Difficulty == (int)DifficultyLevel.Impossible;

        /// <summary>How hard it is and what is found, as usual again. Everything else stays as it was set.</summary>
        public void UsualFights()
        {
            var usual = new GameSettings();
            Difficulty = usual.Difficulty;
            HealthFromFoes = usual.HealthFromFoes;
            CrateLuck = usual.CrateLuck;
            DryWells = usual.DryWells;
        }

        /// <summary>What every button does. A device on which two do the same loads with the usual ones.</summary>
        public ButtonPlan Buttons
        {
            get => new ButtonPlan(Keys, PadButtons, SecondPadButtons).PutRight();

            set
            {
                Keys = value.ToSave(ButtonPlan.Keys);
                PadButtons = value.ToSave(ButtonPlan.Pad);
                SecondPadButtons = value.ToSave(ButtonPlan.SecondPad);
            }
        }

        public void StepScreenShake(int direction) => ScreenShake = Step(ShakeOptions, ScreenShake, direction);

        public static string ShakeLabel(int percent) => percent <= 0 ? "Off" : percent < 100 ? "Half" : "Full";

        static int Step(int[] options, int value, int direction) =>
            options[Mathf.Clamp(Array.IndexOf(options, Nearest(options, value)) + Math.Sign(direction), 0, options.Length - 1)];

        static int Nearest(int[] options, int value) => options.OrderBy(option => Math.Abs(option - value)).First();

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

        /// <summary>
        /// Moves to the next or previous resolution in <paramref name="options"/> (sorted, from <see cref="ResolutionOptions"/>).
        /// It stops at either end: one press too many must not throw the screen from the largest to the smallest.
        /// </summary>
        public void StepResolution(int direction, IReadOnlyList<Vector2Int> options)
        {
            if (options.Count == 0)
            {
                return;
            }

            int index = NearestIndex(options, new Vector2Int(Width, Height));
            Vector2Int next = options[Mathf.Clamp(index + Math.Sign(direction), 0, options.Count - 1)];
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
