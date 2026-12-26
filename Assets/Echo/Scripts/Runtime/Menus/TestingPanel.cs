using System;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using UnityEngine;

namespace Echo.Menus
{
    /// <summary>
    /// The tucked-away Testing page. First whose switches the rows below it change, player 1's, player 2's or both; then what counts
    /// for everybody, and what is done at once: heal, one level up, all levels, everything as usual again. At its top the way to every
    /// boss (<see cref="BossesPanel"/>), and in a stage to the level list as well (<see cref="LevelsPanel"/>; the title has it in plain sight).
    /// </summary>
    public static class TestingPanel
    {
        public const string Name = "Testing";

        public const string WhoRow = "Whose";
        public const string InvincibleRow = "Invincible";
        public const string LuckyRow = "Lucky: the last blow misses";
        public const string HealRow = "Heals at once";
        public const string EchoRow = "Endless echo";
        public const string FlasksRow = "Endless flasks";
        public const string MoveRow = "Walking speed";
        public const string AttackRow = "Attack speed";
        public const string DealtRow = "Damage dealt";
        public const string TakenRow = "Damage taken";

        public const string AllStagesRow = "All stages open";
        public const string RespawnRow = "Instant respawn";
        public const string KeepBossRow = "Keep boss progress";
        public const string ResistanceRow = "Bosses' resistance";
        public const string BossDamageRow = "Bosses' damage";
        public const string CapRow = "Level cap";

        public const string HealAllLabel = "Heal everybody now";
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

            // 0 and 1 are the players, 2 is both.
            int who = PlayerDeviceRoster.MaxPlayers;
            panel.AddCycleRow(WhoRow, () => who == PlayerDeviceRoster.MaxPlayers ? "Both" : $"Player {who + 1}", direction =>
            {
                who = (who + (direction < 0 ? PlayerDeviceRoster.MaxPlayers : 1)) % (PlayerDeviceRoster.MaxPlayers + 1);
                panel.RefreshCycleRows();
            });
            Flag(InvincibleRow, one => one.Invincible, (one, on) => one.Invincible = on);
            Flag(LuckyRow, one => one.Lucky, (one, on) => one.Lucky = on);
            Flag(HealRow, one => one.AutoFullHeal, (one, on) => one.AutoFullHeal = on);
            Flag(EchoRow, one => one.EndlessEcho, (one, on) => one.EndlessEcho = on);
            Flag(FlasksRow, one => one.EndlessFlasks, (one, on) => one.EndlessFlasks = on);
            Number(MoveRow, one => one.MoveSpeed, (one, value) => one.MoveSpeed = value, (one, direction) => one.StepMoveSpeed(direction));
            Number(AttackRow, one => one.AttackSpeed, (one, value) => one.AttackSpeed = value, (one, direction) => one.StepAttackSpeed(direction));
            Number(DealtRow, one => one.DamageDealt, (one, value) => one.DamageDealt = value, (one, direction) => one.StepDamageDealt(direction));
            Number(TakenRow, one => one.DamageTaken, (one, value) => one.DamageTaken = value, (one, direction) => one.StepDamageTaken(direction));

            panel.AddHeading("Everybody");
            panel.AddCycleRow(AllStagesRow, () => OnOff(TestingCheats.AllStages), _ => TestingCheats.AllStages = !TestingCheats.AllStages);
            panel.AddCycleRow(RespawnRow, () => OnOff(TestingCheats.InstantRespawn), _ => TestingCheats.InstantRespawn = !TestingCheats.InstantRespawn);
            panel.AddCycleRow(KeepBossRow, () => OnOff(TestingCheats.KeepBossProgress), _ => TestingCheats.KeepBossProgress = !TestingCheats.KeepBossProgress);
            panel.AddCycleRow(ResistanceRow, () => Times(TestingCheats.BossResistance), TestingCheats.StepBossResistance);
            panel.AddCycleRow(BossDamageRow, () => Times(TestingCheats.BossDamage), TestingCheats.StepBossDamage);
            panel.AddCycleRow(CapRow, TestingCheats.LevelCapLabel, TestingCheats.StepLevelCap);
            if (joinManager != null)
            {
                // On the title there is nobody to heal, and a journey sets out with the levels it was left with.
                panel.AddButton(HealAllLabel, () => HealAllPlayers(joinManager));
                panel.AddButton(LevelUpLabel, () => TestingCheats.LevelUp(JourneyProgression.Current));
                panel.AddButton(HighestLabel, () => TestingCheats.LevelUpToHighest(JourneyProgression.Current));
            }

            panel.AddButton(ResetLabel, () =>
            {
                TestingCheats.Reset();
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

            string Show(Func<PlayerCheats, string> value)
            {
                string one = value(First()), two = who == PlayerDeviceRoster.MaxPlayers ? value(TestingCheats.For(1)) : one;
                return one == two ? one : $"{one} / {two}";
            }

            void Flag(string label, Func<PlayerCheats, bool> get, Action<PlayerCheats, bool> set) =>
                panel.AddCycleRow(label, () => Show(one => OnOff(get(one))), _ =>
                {
                    bool on = !get(First());
                    Change(one => set(one, on));
                });

            void Number(string label, Func<PlayerCheats, float> get, Action<PlayerCheats, float> set, Action<PlayerCheats, int> step) =>
                panel.AddCycleRow(label, () => Show(one => Times(get(one))), direction =>
                {
                    step(First(), direction);
                    float value = get(First());
                    Change(one => set(one, value));
                });
        }

        static string OnOff(bool on) => on ? "On" : "Off";

        static string Times(float value) => $"{value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}x";

        public static void HealAllPlayers(PlayerJoinManager joinManager)
        {
            if (joinManager == null)
            {
                return;
            }

            foreach (PlayerController player in joinManager.Players)
            {
                if (player == null)
                {
                    continue;
                }

                if (player.IsDead)
                {
                    player.ForceReviveFull();
                }
                else
                {
                    player.Life.Health.Restore();
                }
            }
        }
    }
}
