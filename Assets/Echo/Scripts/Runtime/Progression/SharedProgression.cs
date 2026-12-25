using System;
using System.Collections.Generic;
using Echo.Session;

namespace Echo.Progression
{
    /// <summary>
    /// Plain-C# shared party levelling and independent 1-of-3 player upgrade offers (D63).
    /// Beaten enemies fill one bar for both players; each level queues a 3-choice offer for every player independently
    /// so neither player ever blocks the other.
    /// </summary>
    public sealed class SharedProgression
    {
        public const int ChoicesPerOffer = 3;

        static readonly UpgradeKind[] AllUpgrades =
        {
            UpgradeKind.SwordDamage,
            UpgradeKind.MaxHealth,
            UpgradeKind.AttackSpeed,
            UpgradeKind.EchoLength,
            UpgradeKind.EchoCharge,
        };

        readonly ProgressionConfig _config;
        readonly PlayerUpgrades[] _upgrades = new PlayerUpgrades[PlayerDeviceRoster.MaxPlayers];
        readonly Queue<UpgradeKind[]>[] _pending = new Queue<UpgradeKind[]>[PlayerDeviceRoster.MaxPlayers];
        readonly int[] _offersGenerated = new int[PlayerDeviceRoster.MaxPlayers];
        int _seed;

        public SharedProgression(ProgressionConfig config, int seed = 17)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _seed = seed;
            for (int i = 0; i < PlayerDeviceRoster.MaxPlayers; i++)
            {
                _upgrades[i] = new PlayerUpgrades();
                _pending[i] = new Queue<UpgradeKind[]>();
            }
        }

        public ProgressionConfig Config => _config;
        public int Level { get; private set; } = 1;
        public int Memory { get; private set; }
        public int TotalMemoryEarned { get; private set; }
        public int EffectiveMaxLevel => Echo.Menus.TestingCheats.EffectiveMaxLevel(_config.MaxLevel);
        public bool IsMaxLevel => Level >= EffectiveMaxLevel;
        public int MemoryForNextLevel => IsMaxLevel ? 0 : _config.MemoryForLevel(Level);
        public float ProgressFraction => IsMaxLevel ? 1f : Math.Min(1f, (float)Memory / Math.Max(1, MemoryForNextLevel));

        public event Action<int> LeveledUp;
        public event Action<int, UpgradeKind> UpgradePicked;

        public PlayerUpgrades UpgradesFor(int playerIndex) =>
            playerIndex >= 0 && playerIndex < _upgrades.Length ? _upgrades[playerIndex] : _upgrades[0];

        /// <summary>How many level-up choices are currently waiting for <paramref name="playerIndex"/>.</summary>
        public int PendingCountFor(int playerIndex) =>
            playerIndex >= 0 && playerIndex < _pending.Length ? _pending[playerIndex].Count : 0;

        /// <summary>The active 1-of-3 upgrade offer for <paramref name="playerIndex"/>, or null if none pending.</summary>
        public IReadOnlyList<UpgradeKind> CurrentOfferFor(int playerIndex)
        {
            if (playerIndex < 0 || playerIndex >= _pending.Length || _pending[playerIndex].Count == 0)
            {
                return null;
            }

            return _pending[playerIndex].Peek();
        }

        /// <summary>
        /// Ensures a late-joining player receives the same number of level-up choices already earned by the party.
        /// </summary>
        public void EnsurePlayerCaughtUp(int playerIndex)
        {
            if (playerIndex < 0 || playerIndex >= _pending.Length)
            {
                return;
            }

            int earnedLevels = Level - 1;
            while (_offersGenerated[playerIndex] < earnedLevels)
            {
                QueueOffer(playerIndex);
            }
        }

        /// <summary>
        /// Adds collected memory to the shared bar. Returns how many levels were gained (0 if none).
        /// </summary>
        public int AddMemory(int amount)
        {
            if (amount <= 0)
            {
                return 0;
            }

            TotalMemoryEarned += amount;
            if (IsMaxLevel)
            {
                return 0;
            }

            Memory += amount;
            int gained = 0;
            while (!IsMaxLevel)
            {
                int needed = _config.MemoryForLevel(Level);
                if (Memory < needed)
                {
                    break;
                }

                Memory -= needed;
                Level++;
                gained++;
                for (int i = 0; i < PlayerDeviceRoster.MaxPlayers; i++)
                {
                    QueueOffer(i);
                }

                LeveledUp?.Invoke(Level);
            }

            if (IsMaxLevel)
            {
                Memory = 0;
            }

            return gained;
        }

        /// <summary>
        /// Picks option <paramref name="optionIndex"/> (0..2) for <paramref name="playerIndex"/> without affecting any
        /// other player. Returns true and outputs the chosen upgrade if a choice was pending.
        /// </summary>
        public bool TryPick(int playerIndex, int optionIndex, out UpgradeKind chosen)
        {
            chosen = default;
            if (playerIndex < 0 || playerIndex >= _pending.Length || _pending[playerIndex].Count == 0)
            {
                return false;
            }

            UpgradeKind[] offer = _pending[playerIndex].Peek();
            if (optionIndex < 0 || optionIndex >= offer.Length)
            {
                return false;
            }

            _pending[playerIndex].Dequeue();
            chosen = offer[optionIndex];
            _upgrades[playerIndex].Apply(chosen, _config);
            UpgradePicked?.Invoke(playerIndex, chosen);
            return true;
        }

        /// <summary>Restores saved level and memory progress onto a fresh progression instance.</summary>
        public void RestoreProgress(int level, int memory)
        {
            int clampedLevel = Math.Max(1, Math.Min(EffectiveMaxLevel, level));
            Level = clampedLevel;
            if (IsMaxLevel)
            {
                Memory = 0;
            }
            else
            {
                int cap = Math.Max(0, _config.MemoryForLevel(Level) - 1);
                Memory = Math.Max(0, Math.Min(cap, memory));
            }
        }

        void QueueOffer(int playerIndex)
        {
            _offersGenerated[playerIndex]++;
            var eligible = new List<UpgradeKind>(AllUpgrades.Length);
            PlayerUpgrades current = _upgrades[playerIndex];
            for (int i = 0; i < AllUpgrades.Length; i++)
            {
                if (current.IsEligible(AllUpgrades[i], _config))
                {
                    eligible.Add(AllUpgrades[i]);
                }
            }

            // Deterministic Fisher-Yates shuffle seeded per player & level so each player gets a fresh varied 1-of-3 hand.
            int state = unchecked(_seed * 31 + playerIndex * 1013 + _offersGenerated[playerIndex] * 7919);
            for (int i = eligible.Count - 1; i > 0; i--)
            {
                state = unchecked(state * 1664525 + 1013904223);
                int j = (int)((uint)state % (uint)(i + 1));
                (eligible[i], eligible[j]) = (eligible[j], eligible[i]);
            }

            int count = Math.Min(ChoicesPerOffer, eligible.Count);
            var offer = new UpgradeKind[count];
            for (int i = 0; i < count; i++)
            {
                offer[i] = eligible[i];
            }

            _pending[playerIndex].Enqueue(offer);
        }
    }
}
