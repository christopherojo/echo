using System;
using System.Linq;
using Echo.Level;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.Menus
{
    /// <summary>
    /// The tucked-away Testing page. First whose switches the rows below it change, one player's or everybody's; then what counts
    /// for everybody, how hard it is, what is found and whether the wells heal (these four are saved with the settings), and what is done at once: heal, levels,
    /// everything as usual again. At its top the way to every
    /// boss (<see cref="BossesPanel"/>), and in a stage to the level list as well (<see cref="LevelsPanel"/>; the title has it in plain sight),
    /// and there the next puzzle is done for a party that is stuck, who play on from where they stand (N376).
    /// </summary>
    public static class TestingPanel
    {
        public const string Name = "Testing";

        public const string ClearPuzzleLabel = "Clear next puzzle";
        public const string NoPuzzleLabel = "No puzzle left here";

        public const string WhoRow = "Whose";
        public const string InvincibleRow = "Invincible";
        public const string LuckyRow = "Lucky";
        public const string InstantHealRow = "Instant heal";
        public const string EchoRow = "Endless echo";
        public const string EchoDelayRow = "Echo delay";
        public const string FlasksRow = "Endless flasks";
        public const string CooldownRow = "No attack cooldown";
        public const string MoveRow = "Walking speed";
        public const string AttackRow = "Attack speed";
        public const string DealtRow = "Damage dealt";
        public const string TakenRow = "Damage taken";

        public const string AllUpgradesLabel = "All upgrades";
        public const string ClearUpgradesLabel = "Clear upgrades";

        public const string DifficultyRow = "Difficulty";
        public const string HealthRow = "Health from enemies";
        public const string CrateRow = "Finds in crates";
        public const string DryWellsRow = "No healing before bosses";
        public const string AllStagesRow = "All stages open";
        public const string RespawnRow = "Instant respawn";
        public const string KeepBossRow = "Keep boss progress";
        public const string ResistanceRow = "Bosses' resistance";
        public const string BossDamageRow = "Bosses' damage";
        public const string CapRow = "Level cap";

        public const string FullHealLabel = "Full heal";
        public const string LevelUpLabel = "Level up now";
        public const string HighestLabel = "To the highest level";
        public const string ResetLabel = "Reset cheats";

        /// <param name="openLevels">Null where the level list has its own place.</param>
        public static MenuPanel Create(Transform canvas, Color background, Action openLevels, Action openBosses, Action back, PlayerJoinManager joinManager = null)
        {
            var panel = new MenuPanel(canvas, Name, "Testing & Cheats", background, itemHeight: 50f, spacing: 2f, titleHeight: 78f, titleFontSize: 52);
            panel.LetScroll();

            if (openLevels != null)
            {
                panel.AddButton(LevelsPanel.Name, () => openLevels());
            }

            panel.AddButton(BossesPanel.Name, () => openBosses());
            if (joinManager != null)
            {
                AddClearPuzzle(panel, canvas, joinManager);
            }

            // The players, and after the last of them all together.
            int who = PlayerDeviceRoster.MaxPlayers;
            panel.AddCycleRow(WhoRow, () => who == PlayerDeviceRoster.MaxPlayers ? "Both" : $"Player {who + 1}", direction =>
            {
                who = (who + (direction < 0 ? PlayerDeviceRoster.MaxPlayers : 1)) % (PlayerDeviceRoster.MaxPlayers + 1);
                panel.RefreshCycleRows();
            });
            Flag(InvincibleRow, one => one.Invincible, (one, on) => one.Invincible = on);
            Flag(LuckyRow, one => one.Lucky, (one, on) => one.Lucky = on);
            Flag(InstantHealRow, one => one.InstantHeal, (one, on) => one.InstantHeal = on);
            Flag(EchoRow, one => one.EndlessEcho, (one, on) => one.EndlessEcho = on);
            Number(EchoDelayRow, one => one.EchoDelay, (one, value) => one.EchoDelay = value, (one, direction) => one.StepEchoDelay(direction), Seconds);
            Flag(FlasksRow, one => one.EndlessFlasks, (one, on) => one.EndlessFlasks = on);
            Flag(CooldownRow, one => one.NoCooldown, (one, on) => one.NoCooldown = on);
            Number(MoveRow, one => one.MoveSpeed, (one, value) => one.MoveSpeed = value, (one, direction) => one.StepMoveSpeed(direction));
            Number(AttackRow, one => one.AttackSpeed, (one, value) => one.AttackSpeed = value, (one, direction) => one.StepAttackSpeed(direction));
            Number(DealtRow, one => one.DamageDealt, (one, value) => one.DamageDealt = value, (one, direction) => one.StepDamageDealt(direction));
            Number(TakenRow, one => one.DamageTaken, (one, value) => one.DamageTaken = value, (one, direction) => one.StepDamageTaken(direction));

            if (joinManager != null)
            {
                panel.AddButton(AllUpgradesLabel, () => ChangeUpgrades((progress, player) => progress.ChooseAll(player)));
                panel.AddButton(ClearUpgradesLabel, () => ChangeUpgrades((progress, player) => progress.ChooseAnew(player)));
            }

            panel.AddHeading("Everybody");
            panel.AddCycleRow(DifficultyRow, () => SettingsService.Current.DifficultyLabel, direction =>
            {
                SettingsService.Change(s => s.StepDifficulty(direction));
                // Impossible also decides whether anything heals before a boss.
                panel.RefreshCycleRows();
            });
            panel.AddCycleRow(HealthRow, () => SettingsService.Current.HealthLabel, direction => SettingsService.Change(s => s.StepHealthFromFoes(direction)));
            panel.AddCycleRow(CrateRow, () => SettingsService.Current.CrateLabel, direction => SettingsService.Change(s => s.StepCrateLuck(direction)));
            panel.AddCycleRow(DryWellsRow, () => SettingsService.Current.DryWellsLabel, _ => SettingsService.Change(s => s.SwitchDryWells()));
            panel.AddCycleRow(AllStagesRow, () => OnOff(TestingCheats.AllStages), _ => TestingCheats.AllStages = !TestingCheats.AllStages);
            panel.AddCycleRow(RespawnRow, () => OnOff(TestingCheats.InstantRespawn), _ => TestingCheats.InstantRespawn = !TestingCheats.InstantRespawn);
            panel.AddCycleRow(KeepBossRow, () => OnOff(TestingCheats.KeepBossProgress), _ => TestingCheats.KeepBossProgress = !TestingCheats.KeepBossProgress);
            panel.AddCycleRow(ResistanceRow, () => Times(TestingCheats.BossResistance), TestingCheats.StepBossResistance);
            panel.AddCycleRow(BossDamageRow, () => Times(TestingCheats.BossDamage), TestingCheats.StepBossDamage);
            panel.AddCycleRow(CapRow, TestingCheats.LevelCapLabel, TestingCheats.StepLevelCap);
            if (joinManager != null)
            {
                // On the title there is nobody to heal, and a journey sets out with the levels it was left with.
                panel.AddButton(FullHealLabel, () => FullHeal(joinManager));
                panel.AddButton(LevelUpLabel, () => TestingCheats.LevelUp(JourneyProgression.Current));
                panel.AddButton(HighestLabel, () => TestingCheats.LevelUpToHighest(JourneyProgression.Current));
            }

            panel.AddButton(ResetLabel, () =>
            {
                TestingCheats.Reset();
                SettingsService.Change(settings => settings.UsualFights());
                panel.RefreshCycleRows();
            });
            panel.AddButton("Back", () => back());
            return panel;

            PlayerCheats First() => TestingCheats.For(who == PlayerDeviceRoster.MaxPlayers ? 0 : who);

            // Both get what the first one gets now, so that afterwards they are the same.
            void Change(Action<PlayerCheats> change)
            {
                if (who == PlayerDeviceRoster.MaxPlayers)
                {
                    TestingCheats.ForBoth(change);
                }
                else
                {
                    change(TestingCheats.For(who));
                }
            }

            // For whoever is chosen above, also for a second player who only joins later.
            void ChangeUpgrades(Action<SharedProgression, int> change)
            {
                SharedProgression progress = JourneyProgression.Current;
                for (int i = 0; i < PlayerDeviceRoster.MaxPlayers; i++)
                {
                    if (who != PlayerDeviceRoster.MaxPlayers && who != i)
                    {
                        continue;
                    }

                    change(progress, i);
                    if (i < joinManager.Players.Count && joinManager.Players[i] != null)
                    {
                        joinManager.Players[i].ApplyUpgrades(progress.UpgradesFor(i), grantNew: true);
                    }
                }

                JourneySave.OnChosenAnew(joinManager.gameObject.scene.name, progress);
            }

            string Show(Func<PlayerCheats, string> value)
            {
                if (who != PlayerDeviceRoster.MaxPlayers)
                {
                    return value(First());
                }

                string[] each = Enumerable.Range(0, Math.Max(2, joinManager != null ? joinManager.Players.Count : 0)).Select(i => value(TestingCheats.For(i))).ToArray();
                return each.Distinct().Count() == 1 ? each[0] : string.Join(" / ", each);
            }

            void Flag(string label, Func<PlayerCheats, bool> get, Action<PlayerCheats, bool> set) =>
                panel.AddCycleRow(label, () => Show(one => OnOff(get(one))), _ =>
                {
                    bool on = !get(First());
                    Change(one => set(one, on));
                });

            void Number(string label, Func<PlayerCheats, float> get, Action<PlayerCheats, float> set, Action<PlayerCheats, int> step, Func<float, string> name = null) =>
                panel.AddCycleRow(label, () => Show(one => (name ?? Times)(get(one))), direction =>
                {
                    step(First(), direction);
                    float value = get(First());
                    Change(one => set(one, value));
                });
        }

        /// <summary>One of the two stands there, whichever is true when the page opens.</summary>
        static void AddClearPuzzle(MenuPanel panel, Transform canvas, PlayerJoinManager joinManager)
        {
            Button clear = panel.AddButton(ClearPuzzleLabel, () =>
            {
                // Nothing moves behind an open menu, and they have to see what happens.
                PauseMenu menu = canvas.GetComponentInParent<PauseMenu>();
                if (menu != null)
                {
                    menu.Close();
                }

                Riddles.Of(joinManager).SolveNext();
            });
            Button none = panel.AddButton(NoPuzzleLabel, () => { });
            none.interactable = false;
            panel.OnlyWhile(clear, () => Riddles.Of(joinManager).Next() != null);
            panel.OnlyWhile(none, () => Riddles.Of(joinManager).Next() == null);
        }

        static string OnOff(bool on) => on ? "On" : "Off";

        static string Seconds(float value) => value < 0f ? "Usual" : $"{value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)} s";

        static string Times(float value) => $"{value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}x";

        /// <summary>Everybody has all their health, every flask and every echo; whoever was down stands.</summary>
        public static void FullHeal(PlayerJoinManager joinManager)
        {
            foreach (PlayerController player in joinManager.Players)
            {
                if (player != null)
                {
                    player.FullHeal();
                }
            }
        }
    }
}
