using System.Collections.Generic;
using Echo.Session;
using Echo.UI;
using UnityEngine;

namespace Echo.Menus
{
    /// <summary>The settings screen, shared by the title and pause menus. Changes apply and save immediately.</summary>
    public static class SettingsPanel
    {
        public const string Name = "Settings";
        public const string NamesRow = "Show names and effects";
        public const string HintsRow = "Button hints (player 1)";
        public const string ShakeRow = "Screen shake";
        public const string VibrationRow = "Vibration";
        public const string NumbersRow = "Damage numbers";
        public const string PagesRow = "Comic reading speed";

        /// <param name="players">How many play now: each of them, and nobody else, has a row for the colour of their cloak (N398).</param>
        public static MenuPanel Create(Transform canvas, Color background, System.Action back, System.Func<int> players)
        {
            var panel = new MenuPanel(canvas, Name, "Settings", background, itemHeight: 50f, spacing: 4f, titleHeight: 78f, titleFontSize: 52);
            panel.LetScroll();
            for (int player = 0; player < PlayerDeviceRoster.MaxPlayers; player++)
            {
                int before = player;
                CycleRow row = CloakRow.Add(panel, player, players);
                if (player > 0)
                {
                    panel.OnlyWhile(row, () => players() > before);
                }
            }

            panel.AddCycleRow(HintsRow, () => SettingsService.Current.HintsLabel, direction => Change(s => s.StepHints(direction)));

            List<Vector2Int> resolutions = SettingsService.ResolutionOptions();

            panel.AddCycleRow("Display mode", () => SettingsService.Current.Fullscreen ? "Fullscreen" : "Windowed",
                _ => Change(s => s.Fullscreen = !s.Fullscreen));
            panel.AddCycleRow("Resolution", () =>
            {
                GameSettings s = SettingsService.Current;
                Vector2Int size = s.Width > 0 ? new Vector2Int(s.Width, s.Height) : SettingsService.CurrentSize();
                return $"{size.x} x {size.y}";
            }, direction => Change(s =>
            {
                if (s.Width <= 0)
                {
                    Vector2Int current = SettingsService.CurrentSize();
                    s.Width = current.x;
                    s.Height = current.y;
                }

                s.StepResolution(direction, resolutions);
            }));
            panel.AddCycleRow("V-Sync", () => SettingsService.Current.VSync ? "On" : "Off", _ => Change(s => s.VSync = !s.VSync));
            panel.AddCycleRow("Frame-rate cap", () => GameSettings.FrameCapLabel(SettingsService.Current.FrameCap)
                + (SettingsService.Current.VSync ? " (V-Sync on)" : string.Empty), direction => Change(s => s.StepFrameCap(direction)));
            panel.AddCycleRow("Master volume", () => $"{SettingsService.Current.MasterVolume}%", direction => Change(s => s.StepVolume(direction)));
            panel.AddCycleRow("SFX volume", () => $"{SettingsService.Current.SfxVolume}%", direction => Change(s => s.StepSfxVolume(direction)));
            panel.AddCycleRow("Music volume", () => $"{SettingsService.Current.MusicVolume}%", direction => Change(s => s.StepMusicVolume(direction)));
            panel.AddCycleRow(ShakeRow, () => GameSettings.ShakeLabel(SettingsService.Current.ScreenShake), direction => Change(s => s.StepScreenShake(direction)));
            panel.AddCycleRow(VibrationRow, () => SettingsService.Current.Vibration ? "On" : "Off", _ => Change(s => s.Vibration = !s.Vibration));
            panel.AddCycleRow(NumbersRow, () => SettingsService.Current.DamageNumbers ? "On" : "Off", _ => Change(s => s.DamageNumbers = !s.DamageNumbers));
            panel.AddCycleRow(PagesRow, () => SettingsService.Current.PagesLabel, direction => Change(s => s.StepPages(direction)));
            panel.AddCycleRow("Auto-return when down", () => SettingsService.Current.AutoReturnOnDown ? "On" : "Off",
                _ => Change(s => s.AutoReturnOnDown = !s.AutoReturnOnDown));
            panel.AddCycleRow(NamesRow, () => SymbolNames.Shown ? "On" : "Off", _ => SymbolNames.Shown = !SymbolNames.Shown);
            panel.AddButton("Back", () => back());
            WriteVersion(panel.Root.transform);
            return panel;
        }

        /// <summary>Small in the corner, so that whoever reports something can say which build it was (see the list in README.md).</summary>
        static void WriteVersion(Transform page)
        {
            PenText version = PenText.Create("Version", page, $"Version {Application.version}", 22, TextAnchor.LowerRight, new Color(InkUi.Cream.r, InkUi.Cream.g, InkUi.Cream.b, 0.55f));
            RectTransform at = version.rectTransform;
            at.anchorMin = at.anchorMax = at.pivot = new Vector2(1f, 0f);
            at.sizeDelta = new Vector2(320f, 32f);
            at.anchoredPosition = new Vector2(-38f, 26f);
        }

        static void Change(System.Action<GameSettings> edit) => SettingsService.Change(edit);
    }
}
