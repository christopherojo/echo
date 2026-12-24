using System;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Menus
{
    /// <summary>
    /// Tucked-away Testing & Cheats panel: direct stage warp (<see cref="LevelsPanel"/>) plus live testing aids
    /// (instant heal, auto-heal, invincibility, instant respawn, no cooldown / infinite echo, and damage multipliers).
    /// </summary>
    public static class TestingPanel
    {
        public const string Name = "Testing";

        public static MenuPanel Create(Transform canvas, Color background, Action openLevels, Action back, PlayerJoinManager joinManager = null)
        {
            var panel = new MenuPanel(canvas, Name, "Testing & Cheats", background);

            if (openLevels != null)
            {
                panel.AddButton(LevelsPanel.Name, () => openLevels());
            }

            if (joinManager != null)
            {
                panel.AddButton("Instant Heal All", () => HealAllPlayers(joinManager));
            }

            panel.AddCycleRow("Auto Full Heal", () => TestingCheats.AutoFullHeal ? "On" : "Off",
                _ => TestingCheats.AutoFullHeal = !TestingCheats.AutoFullHeal);
            panel.AddCycleRow("Invincibility", () => TestingCheats.Invincible ? "On" : "Off",
                _ => TestingCheats.Invincible = !TestingCheats.Invincible);
            panel.AddCycleRow("Instant Respawn", () => TestingCheats.InstantRespawn ? "On" : "Off",
                _ => TestingCheats.InstantRespawn = !TestingCheats.InstantRespawn);
            panel.AddCycleRow("No Cooldown / Inf. Echo", () => TestingCheats.NoCooldown ? "On" : "Off",
                _ => TestingCheats.NoCooldown = !TestingCheats.NoCooldown);
            panel.AddCycleRow("Damage Dealt", TestingCheats.DamageDealtLabel,
                dir => TestingCheats.StepDamageDealt(dir));
            panel.AddCycleRow("Damage Taken", TestingCheats.DamageTakenLabel,
                dir => TestingCheats.StepDamageTaken(dir));
            panel.AddButton("Reset Cheats", TestingCheats.Reset);
            panel.AddButton("Back", () => back());
            return panel;
        }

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
