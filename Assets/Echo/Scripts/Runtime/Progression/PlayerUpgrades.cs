using System;

namespace Echo.Progression
{
    /// <summary>Individual upgrades a player may choose at each shared level (D63).</summary>
    public enum UpgradeKind
    {
        SwordDamage,
        MaxHealth,
        AttackSpeed,
        EchoLength,
        EchoCharge,
    }

    /// <summary>Plain-C# record of one player's chosen upgrades for the current journey.</summary>
    public sealed class PlayerUpgrades
    {
        readonly int[] _counts = new int[Enum.GetValues(typeof(UpgradeKind)).Length];

        public float DamageMultiplier { get; private set; } = 1f;
        public float BonusMaxHealth { get; private set; }
        public float AttackSpeedMultiplier { get; private set; } = 1f;
        public float BonusEchoDuration { get; private set; }
        public int BonusEchoCharges { get; private set; }
        public int TotalPicked { get; private set; }

        public int CountOf(UpgradeKind kind) => _counts[(int)kind];

        public void Apply(UpgradeKind kind, ProgressionConfig config)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            _counts[(int)kind]++;
            TotalPicked++;
            switch (kind)
            {
                case UpgradeKind.SwordDamage:
                    DamageMultiplier += config.DamageStep;
                    break;
                case UpgradeKind.MaxHealth:
                    BonusMaxHealth += config.HealthStep;
                    break;
                case UpgradeKind.AttackSpeed:
                    AttackSpeedMultiplier += config.AttackSpeedStep;
                    break;
                case UpgradeKind.EchoLength:
                    BonusEchoDuration += config.EchoLengthStep;
                    break;
                case UpgradeKind.EchoCharge:
                    BonusEchoCharges = Math.Min(config.MaxExtraEchoCharges, BonusEchoCharges + 1);
                    break;
            }
        }

        public bool IsEligible(UpgradeKind kind, ProgressionConfig config)
        {
            if (kind == UpgradeKind.EchoCharge)
            {
                return BonusEchoCharges < config.MaxExtraEchoCharges;
            }

            return true;
        }

        public static string Title(UpgradeKind kind) => kind switch
        {
            UpgradeKind.SwordDamage => "Keen Edge",
            UpgradeKind.MaxHealth => "Hardy Vessel",
            UpgradeKind.AttackSpeed => "Swift Stance",
            UpgradeKind.EchoLength => "Longer Echo",
            UpgradeKind.EchoCharge => "Extra Echo",
            _ => kind.ToString(),
        };

        public static string Summary(UpgradeKind kind, ProgressionConfig config) => kind switch
        {
            UpgradeKind.SwordDamage => $"+{Math.Round(config.DamageStep * 100f)}% Sword Damage",
            UpgradeKind.MaxHealth => $"+{Math.Round(config.HealthStep)} Max Health",
            UpgradeKind.AttackSpeed => $"+{Math.Round(config.AttackSpeedStep * 100f)}% Attack Speed",
            UpgradeKind.EchoLength => $"+{config.EchoLengthStep:0.0}s Echo Length",
            UpgradeKind.EchoCharge => "+1 Echo Charge",
            _ => "",
        };
    }
}
