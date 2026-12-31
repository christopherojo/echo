using System.Collections.Generic;
using Echo.Menus;
using Echo.Session;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class GameSettingsTests
    {
        [Test]
        public void Volume_StepsByTenAndClamps()
        {
            var settings = new GameSettings { MasterVolume = 90 };
            settings.StepVolume(1);
            Assert.That(settings.MasterVolume, Is.EqualTo(100));
            settings.StepVolume(1);
            Assert.That(settings.MasterVolume, Is.EqualTo(100));
            settings.MasterVolume = 0;
            settings.StepVolume(-1);
            Assert.That(settings.MasterVolume, Is.EqualTo(0));
        }

        [Test]
        public void FrameCap_CyclesThroughOptionsAndWraps()
        {
            var settings = new GameSettings { FrameCap = 0 };
            settings.StepFrameCap(-1);
            Assert.That(settings.FrameCap, Is.EqualTo(240));
            settings.StepFrameCap(1);
            Assert.That(settings.FrameCap, Is.EqualTo(0));
            settings.StepFrameCap(1);
            Assert.That(settings.FrameCap, Is.EqualTo(30));
            Assert.That(GameSettings.FrameCapLabel(0), Is.EqualTo("Unlimited"));
        }

        [Test]
        public void ResolutionOptions_AreDistinctSortedAndIncludeCurrent()
        {
            var available = new[] { new Vector2Int(1920, 1080), new Vector2Int(1280, 720), new Vector2Int(1920, 1080) };

            List<Vector2Int> options = GameSettings.ResolutionOptions(available, new Vector2Int(1600, 900));

            Assert.That(options, Is.EqualTo(new[] { new Vector2Int(1280, 720), new Vector2Int(1600, 900), new Vector2Int(1920, 1080) }));
        }

        [Test]
        public void StepResolution_MovesFromTheNearestOption()
        {
            var options = new List<Vector2Int> { new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(2560, 1440) };
            var settings = new GameSettings { Width = 1900, Height = 1000 };

            settings.StepResolution(1, options);

            Assert.That(new Vector2Int(settings.Width, settings.Height), Is.EqualTo(new Vector2Int(2560, 1440)));
            settings.StepResolution(1, options);
            Assert.That(new Vector2Int(settings.Width, settings.Height), Is.EqualTo(new Vector2Int(2560, 1440)), "It stops at the largest.");
            for (int i = 0; i < 5; i++)
            {
                settings.StepResolution(-1, options);
            }

            Assert.That(new Vector2Int(settings.Width, settings.Height), Is.EqualTo(new Vector2Int(1280, 720)), "And at the smallest.");
        }

        [Test]
        public void Difficulty_RightIsHarder_AndStopsAtBothEnds()
        {
            var settings = new GameSettings();
            Assert.That(settings.Difficulty, Is.EqualTo((int)DifficultyLevel.AsMany));
            settings.StepDifficulty(-1);
            Assert.That(settings.Difficulty, Is.EqualTo((int)DifficultyLevel.AsMany));
            var names = new System.Collections.Generic.List<string> { settings.DifficultyLabel };
            for (int i = 0; i < 9; i++)
            {
                int before = settings.Difficulty;
                settings.StepDifficulty(1);
                if (settings.Difficulty != before)
                {
                    names.Add(settings.DifficultyLabel);
                }
            }

            Assert.That(names, Is.EqualTo(new[] { "As many as play", "As for two", "As for three", "As for four", "Evil", "Impossible" }));
            Assert.That(settings.Difficulty, Is.EqualTo((int)DifficultyLevel.Impossible));
            Assert.That(GameSettings.FromJson(settings.ToJson()).Difficulty, Is.EqualTo((int)DifficultyLevel.Impossible));
            Assert.That(GameSettings.FromJson("{\"Difficulty\":77}").Difficulty, Is.EqualTo((int)DifficultyLevel.Impossible));
        }

        [Test]
        public void UsualFights_TakesBackTheDifficultyAndWhatIsFound_AndNothingElse()
        {
            var settings = new GameSettings { MasterVolume = 40, Vibration = false };
            settings.StepDifficulty(1);
            settings.StepHealthFromFoes(-1);
            settings.StepCrateLuck(1);
            settings.SwitchDryWells();
            settings.UsualFights();
            var usual = new GameSettings();
            Assert.That(new[] { settings.Difficulty, settings.HealthFromFoes, settings.CrateLuck },
                Is.EqualTo(new[] { usual.Difficulty, usual.HealthFromFoes, usual.CrateLuck }));
            Assert.That(settings.DryWells, Is.False);
            Assert.That(settings.MasterVolume, Is.EqualTo(40));
            Assert.That(settings.Vibration, Is.False);
        }

        [Test]
        public void DryWells_AreSaved_AndImpossibleDecidesByItself()
        {
            Assert.That(GameSettings.FromJson("{}").DryWells, Is.False, "An older file: they heal.");
            var settings = new GameSettings();
            Assert.That(settings.DryWellsLabel, Is.EqualTo("Off"));
            settings.SwitchDryWells();
            Assert.That(settings.DryWellsLabel, Is.EqualTo("On"));
            Assert.That(GameSettings.FromJson(settings.ToJson()).DryWells, Is.True);

            settings.SwitchDryWells();
            settings.Difficulty = (int)DifficultyLevel.Impossible;
            Assert.That(settings.DryWellsLabel, Is.EqualTo("On (Impossible)"));
            settings.SwitchDryWells();
            settings.Difficulty = (int)DifficultyLevel.Evil;
            Assert.That(settings.DryWellsLabel, Is.EqualTo("Off"), "What was chosen for the others stays.");
        }

        [Test]
        public void OwnButtons_AreSaved_AndAFileInWhichTwoAreTheSame_LoadsAsTheUsualOnes()
        {
            var settings = new GameSettings();
            ButtonPlan plan = settings.Buttons;
            plan.Set(ButtonPlan.Keys, GameButton.Jump, "<Keyboard>/f");
            settings.Buttons = plan;
            GameSettings loaded = GameSettings.FromJson(settings.ToJson());
            Assert.That(loaded.Buttons.At(ButtonPlan.Keys, GameButton.Jump), Is.EqualTo("<Keyboard>/f"));
            Assert.That(loaded.Buttons.At(ButtonPlan.Pad, GameButton.Jump), Is.EqualTo("<Gamepad>/buttonSouth"));

            plan.Set(ButtonPlan.Keys, GameButton.Jump, "<Keyboard>/k");
            settings.Buttons = plan;
            Assert.That(GameSettings.FromJson(settings.ToJson()).Buttons.SameAs(new ButtonPlan()), Is.True);
        }

        [Test]
        public void AFileFromBeforeEachPadHadItsOwnButtons_GivesBothTheSame_AndFromThenOnTheyAreApart()
        {
            string[] shared = new ButtonPlan().ToSave(ButtonPlan.Pad);
            shared[(int)GameButton.Echo] = "<Gamepad>/rightTrigger";
            string old = $"{{\"MasterVolume\":40,\"PadButtons\":[{string.Join(",", System.Array.ConvertAll(shared, one => $"\"{one}\""))}]}}";
            GameSettings settings = GameSettings.FromJson(old);
            Assert.That(settings.Buttons.At(ButtonPlan.Pad, GameButton.Echo), Is.EqualTo("<Gamepad>/rightTrigger"));
            Assert.That(settings.Buttons.At(ButtonPlan.SecondPad, GameButton.Echo), Is.EqualTo("<Gamepad>/rightTrigger"), "As they had it.");

            ButtonPlan plan = settings.Buttons;
            plan.Set(ButtonPlan.Pad, GameButton.Echo, "<Gamepad>/rightStickPress");
            settings.Buttons = plan;
            GameSettings loaded = GameSettings.FromJson(settings.ToJson());
            Assert.That(loaded.Buttons.At(ButtonPlan.Pad, GameButton.Echo), Is.EqualTo("<Gamepad>/rightStickPress"));
            Assert.That(loaded.Buttons.At(ButtonPlan.SecondPad, GameButton.Echo), Is.EqualTo("<Gamepad>/rightTrigger"), "The second player's stays.");

            plan.Set(ButtonPlan.SecondPad, GameButton.Echo, "<Gamepad>/buttonSouth");
            settings.Buttons = plan;
            loaded = GameSettings.FromJson(settings.ToJson());
            Assert.That(loaded.Buttons.At(ButtonPlan.SecondPad, GameButton.Echo), Is.EqualTo("<Gamepad>/rightShoulder"), "Two on one: the usual ones,");
            Assert.That(loaded.Buttons.At(ButtonPlan.Pad, GameButton.Echo), Is.EqualTo("<Gamepad>/rightStickPress"), "but only on that pad.");
        }

        [Test]
        public void WhichButtonsAreShown_GoesRound_IsSaved_AndRepaired()
        {
            var settings = new GameSettings();
            Assert.That(settings.HintsLabel, Is.EqualTo("Automatic"));
            settings.StepHints(1);
            Assert.That(settings.HintsLabel, Is.EqualTo("Controller"));
            Assert.That(GameSettings.FromJson(settings.ToJson()).Hints, Is.EqualTo((int)ButtonHints.Controller));
            settings.StepHints(1);
            Assert.That(settings.HintsLabel, Is.EqualTo("Keyboard"));
            settings.StepHints(1);
            Assert.That(settings.HintsLabel, Is.EqualTo("Automatic"));
            Assert.That(GameSettings.FromJson("{\"Hints\":9}").Hints, Is.InRange(0, 2));
        }

        [Test]
        public void AnOldFile_WithWhatIsNoSettingAnyMore_StillLoads()
        {
            GameSettings old = GameSettings.FromJson("{\"MasterVolume\":40,\"DamageTakenOne\":25,\"DamageTakenTwo\":300,\"JAndKInMenus\":false}");
            Assert.That(old.MasterVolume, Is.EqualTo(40));
            Assert.That(old.Buttons.SameAs(new ButtonPlan()), Is.True);
        }

        [Test]
        public void ShakeVibrationAndNumbers_AreOnAtFirst_AreSaved_AndRepaired()
        {
            GameSettings old = GameSettings.FromJson("{\"MasterVolume\":40}");
            Assert.That(old.ShakeShare, Is.EqualTo(1f));
            Assert.That(old.Vibration, Is.True);
            Assert.That(old.DamageNumbers, Is.True);

            var settings = new GameSettings { Vibration = false, DamageNumbers = false };
            settings.StepScreenShake(-1);
            Assert.That(GameSettings.ShakeLabel(settings.ScreenShake), Is.EqualTo("Half"));
            settings.StepScreenShake(-1);
            settings.StepScreenShake(-1);
            GameSettings loaded = GameSettings.FromJson(settings.ToJson());
            Assert.That(loaded.ShakeShare, Is.EqualTo(0f));
            Assert.That(loaded.Vibration, Is.False);
            Assert.That(loaded.DamageNumbers, Is.False);

            GameSettings broken = GameSettings.FromJson("{\"ScreenShake\":70}");
            Assert.That(broken.ScreenShake, Is.EqualTo(50));
        }

        [Test]
        public void Json_RoundTrips()
        {
            var settings = new GameSettings { Fullscreen = false, Width = 1280, Height = 720, VSync = false, FrameCap = 144, MasterVolume = 30, SfxVolume = 80, MusicVolume = 50 };

            GameSettings loaded = GameSettings.FromJson(settings.ToJson());

            Assert.That(loaded.Fullscreen, Is.False);
            Assert.That(loaded.Width, Is.EqualTo(1280));
            Assert.That(loaded.Height, Is.EqualTo(720));
            Assert.That(loaded.VSync, Is.False);
            Assert.That(loaded.FrameCap, Is.EqualTo(144));
            Assert.That(loaded.MasterVolume, Is.EqualTo(30));
            Assert.That(loaded.SfxVolume, Is.EqualTo(80));
            Assert.That(loaded.MusicVolume, Is.EqualTo(50));
        }

        [Test]
        public void FromJson_MissingOrBadValues_FallBackToDefaults()
        {
            Assert.That(GameSettings.FromJson(string.Empty).MasterVolume, Is.EqualTo(new GameSettings().MasterVolume));

            GameSettings fixedUp = GameSettings.FromJson("{\"MasterVolume\":137,\"FrameCap\":75,\"Width\":-5,\"Height\":10}");

            Assert.That(fixedUp.MasterVolume, Is.EqualTo(100));
            Assert.That(fixedUp.FrameCap, Is.EqualTo(0));
            Assert.That(fixedUp.Width, Is.EqualTo(0));
            Assert.That(fixedUp.Height, Is.EqualTo(0));
        }
    }
}
