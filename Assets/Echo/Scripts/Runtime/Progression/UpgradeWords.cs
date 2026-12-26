using System;
using System.Globalization;

namespace Echo.Progression
{
    /// <summary>What an upgrade does in plain words and numbers: "Sword damage", "+15%", and "+30%" once it is chosen again.</summary>
    public static class UpgradeWords
    {
        /// <summary>What gets better.</summary>
        public static string What(UpgradeKind kind) => kind switch
        {
            UpgradeKind.SwordDamage => "Sword damage",
            UpgradeKind.MaxHealth => "Max health",
            UpgradeKind.AttackSpeed => "Swing speed",
            UpgradeKind.EchoLength => "Echo time",
            UpgradeKind.EchoCharge => "More echoes",
            UpgradeKind.RunSpeed => "Run speed",
            UpgradeKind.RollReach => "Roll length",
            UpgradeKind.ParryWindow => "Parry time",
            UpgradeKind.Lifeblood => "Health per kill",
            _ => kind.ToString(),
        };

        /// <summary>One word, for under a small sign.</summary>
        public static string Short(UpgradeKind kind) => kind switch
        {
            UpgradeKind.SwordDamage => "Damage",
            UpgradeKind.MaxHealth => "Health",
            UpgradeKind.AttackSpeed => "Swing",
            UpgradeKind.EchoLength => "Echo",
            UpgradeKind.EchoCharge => "Echoes",
            UpgradeKind.RunSpeed => "Run",
            UpgradeKind.RollReach => "Roll",
            UpgradeKind.ParryWindow => "Parry",
            UpgradeKind.Lifeblood => "Per kill",
            _ => kind.ToString(),
        };

        /// <summary>What it gives in all after it was chosen <paramref name="times"/> times.</summary>
        public static string Gives(UpgradeKind kind, int times, ProgressionConfig config) => kind switch
        {
            UpgradeKind.SwordDamage => Percent(times * config.DamageStep),
            UpgradeKind.MaxHealth => Plus(times * config.HealthStep),
            UpgradeKind.AttackSpeed => Percent(times * config.AttackSpeedStep),
            UpgradeKind.EchoLength => Plus(times * config.EchoLengthStep) + " s",
            UpgradeKind.EchoCharge => Plus(Math.Min(times, config.MaxExtraEchoCharges)),
            UpgradeKind.RunSpeed => Percent(times * config.RunSpeedStep),
            UpgradeKind.RollReach => Percent(times * config.RollReachStep),
            UpgradeKind.ParryWindow => Plus(times * config.ParryWindowStep) + " s",
            UpgradeKind.Lifeblood => Plus(times * config.LifebloodStep),
            _ => "",
        };

        static string Percent(float share) => Plus((float)Math.Round(share * 100f)) + "%";

        static string Plus(float value) => "+" + value.ToString("0.###", CultureInfo.InvariantCulture);
    }
}
