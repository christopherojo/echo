using System;

namespace Echo.Progression
{
    /// <summary>Individual upgrades a player may choose at each shared level (D63). Saved by number: only add at the end.</summary>
    public enum UpgradeKind
    {
        SwordDamage,
        MaxHealth,
        AttackSpeed,
        EchoLength,
        EchoCharge,
        RunSpeed,
        RollReach,
        ParryWindow,
        Lifeblood,
    }

    /// <summary>Plain-C# record of one player's chosen upgrades for the current journey. Every kind has a most.</summary>
    public sealed class PlayerUpgrades
    {
        public static readonly UpgradeKind[] All = (UpgradeKind[])Enum.GetValues(typeof(UpgradeKind));

        readonly int[] _counts = new int[All.Length];

        public float DamageMultiplier { get; private set; } = 1f;
        public float BonusMaxHealth { get; private set; }
        public float AttackSpeedMultiplier { get; private set; } = 1f;
        public float BonusEchoDuration { get; private set; }
        public int BonusEchoCharges { get; private set; }

        /// <summary>Times the ordinary running speed.</summary>
        public float RunSpeedMultiplier { get; private set; } = 1f;

        /// <summary>Times the ordinary length of a roll.</summary>
        public float RollReachMultiplier { get; private set; } = 1f;

        /// <summary>Added to the time a parry catches a blow (s).</summary>
        public float BonusParryWindow { get; private set; }

        /// <summary>Health that comes back with every enemy this player beats.</summary>
        public float HealthPerEnemy { get; private set; }

        public int TotalPicked { get; private set; }

        public int CountOf(UpgradeKind kind) => _counts[(int)kind];

        public void Apply(UpgradeKind kind, ProgressionConfig config)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            _counts[(int)kind]++;
            Count(config);
        }

        /// <summary>How often each kind was chosen, by its number: what is saved.</summary>
        public int[] Picks() => (int[])_counts.Clone();

        /// <summary>Back to saved choices. Kinds a shorter list doesn't know yet count as never chosen; no kind goes over its most.</summary>
        public void SetPicks(int[] picks, ProgressionConfig config)
        {
            for (int i = 0; i < _counts.Length; i++)
            {
                int picked = picks != null && i < picks.Length ? picks[i] : 0;
                _counts[i] = Math.Max(0, Math.Min(config.MostOf((UpgradeKind)i), picked));
            }

            Count(config);
        }

        public bool IsEligible(UpgradeKind kind, ProgressionConfig config) => CountOf(kind) < config.MostOf(kind);

        void Count(ProgressionConfig config)
        {
            DamageMultiplier = 1f + CountOf(UpgradeKind.SwordDamage) * config.DamageStep;
            BonusMaxHealth = CountOf(UpgradeKind.MaxHealth) * config.HealthStep;
            AttackSpeedMultiplier = 1f + CountOf(UpgradeKind.AttackSpeed) * config.AttackSpeedStep;
            BonusEchoDuration = CountOf(UpgradeKind.EchoLength) * config.EchoLengthStep;
            BonusEchoCharges = Math.Min(config.MaxExtraEchoCharges, CountOf(UpgradeKind.EchoCharge));
            RunSpeedMultiplier = 1f + CountOf(UpgradeKind.RunSpeed) * config.RunSpeedStep;
            RollReachMultiplier = 1f + CountOf(UpgradeKind.RollReach) * config.RollReachStep;
            BonusParryWindow = CountOf(UpgradeKind.ParryWindow) * config.ParryWindowStep;
            HealthPerEnemy = CountOf(UpgradeKind.Lifeblood) * config.LifebloodStep;
            TotalPicked = 0;
            for (int i = 0; i < _counts.Length; i++)
            {
                TotalPicked += _counts[i];
            }
        }

        public static string Title(UpgradeKind kind) => kind switch
        {
            UpgradeKind.SwordDamage => "Keen Edge",
            UpgradeKind.MaxHealth => "Hardy Vessel",
            UpgradeKind.AttackSpeed => "Swift Stance",
            UpgradeKind.EchoLength => "Longer Echo",
            UpgradeKind.EchoCharge => "Extra Echo",
            UpgradeKind.RunSpeed => "Fleet Foot",
            UpgradeKind.RollReach => "Long Roll",
            UpgradeKind.ParryWindow => "Steady Guard",
            UpgradeKind.Lifeblood => "Lifeblood",
            _ => kind.ToString(),
        };

        public static string Summary(UpgradeKind kind, ProgressionConfig config) => kind switch
        {
            UpgradeKind.SwordDamage => $"+{Math.Round(config.DamageStep * 100f)}% Sword Damage",
            UpgradeKind.MaxHealth => $"+{Math.Round(config.HealthStep)} Max Health",
            UpgradeKind.AttackSpeed => $"+{Math.Round(config.AttackSpeedStep * 100f)}% Attack Speed",
            UpgradeKind.EchoLength => $"+{config.EchoLengthStep:0.0}s Echo Length",
            UpgradeKind.EchoCharge => "+1 Echo Charge",
            UpgradeKind.RunSpeed => $"+{Math.Round(config.RunSpeedStep * 100f)}% Run Speed",
            UpgradeKind.RollReach => $"+{Math.Round(config.RollReachStep * 100f)}% Roll Distance",
            UpgradeKind.ParryWindow => $"+{config.ParryWindowStep:0.###}s to Parry",
            UpgradeKind.Lifeblood => $"+{Math.Round(config.LifebloodStep)} Health per Kill",
            _ => "",
        };
    }
}
