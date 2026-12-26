using System.Collections.Generic;
using Echo.UI;
using UnityEngine;

namespace Echo.Menus
{
    /// <summary>The settings screen, shared by the title and pause menus. Changes apply and save immediately.</summary>
    public static class SettingsPanel
    {
        public const string Name = "Settings";
        public const string NamesRow = "Show names and effects";
        public const string ShakeRow = "Screen shake";
        public const string VibrationRow = "Vibration";
        public const string NumbersRow = "Damage numbers";

        public const string DifficultyRow = "Difficulty";
        public const string HealthRow = "Health from enemies";
        public const string CrateRow = "Finds in crates";
        public const string MenuKeysRow = "J / K in menus";

        public static MenuPanel Create(Transform canvas, Color background, System.Action back)
        {
            var panel = new MenuPanel(canvas, Name, "Settings", background, itemHeight: 50f, spacing: 4f, titleHeight: 78f, titleFontSize: 52);
            panel.LetScroll();
            CloakRow.Add(panel, 0);
            CloakRow.Add(panel, 1);
            panel.AddCycleRow(DifficultyRow, () => SettingsService.Current.DifficultyLabel, direction => Change(s => s.StepDifficulty(direction)));
            panel.AddCycleRow(HealthRow, () => SettingsService.Current.HealthLabel, direction => Change(s => s.StepHealthFromFoes(direction)));
            panel.AddCycleRow(CrateRow, () => SettingsService.Current.CrateLabel, direction => Change(s => s.StepCrateLuck(direction)));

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
            panel.AddCycleRow("Auto-return when down", () => SettingsService.Current.AutoReturnOnDown ? "On" : "Off",
                _ => Change(s => s.AutoReturnOnDown = !s.AutoReturnOnDown));
            panel.AddCycleRow(MenuKeysRow, () => SettingsService.Current.JAndKInMenus ? "On" : "Off", _ => Change(s => s.JAndKInMenus = !s.JAndKInMenus));
            panel.AddCycleRow(NamesRow, () => SymbolNames.Shown ? "On" : "Off", _ => SymbolNames.Shown = !SymbolNames.Shown);
            panel.AddButton("Back", () => back());
            return panel;
        }

        static void Change(System.Action<GameSettings> edit)
        {
            GameSettings settings = SettingsService.Current.Clone();
            edit(settings);
            SettingsService.Set(settings);
        }
    }
}
