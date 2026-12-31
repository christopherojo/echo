using System;
using System.Collections.Generic;
using Echo.Menus;
using Echo.Session;

namespace Echo.Progression
{
    /// <summary>
    /// Plain-C# shared party levelling and independent 1-of-3 player upgrade offers (D63).
    /// Beaten enemies fill one bar for both players; each level gives every player a choice of three of their own, so
    /// neither player ever blocks the other. What is still to be chosen follows from the level and from what was chosen.
    /// </summary>
    public sealed class SharedProgression
    {
        public const int ChoicesPerOffer = 3;

        readonly ProgressionConfig _config;
        readonly PlayerUpgrades[] _upgrades = new PlayerUpgrades[PlayerDeviceRoster.MaxPlayers];
        readonly UpgradeKind[][] _offers = new UpgradeKind[PlayerDeviceRoster.MaxPlayers][];

        /// <summary>What somebody has really chosen while they try others out; null otherwise.</summary>
        readonly int[][] _own = new int[PlayerDeviceRoster.MaxPlayers][];
        readonly int _seed;
        int _cap;

        public SharedProgression(ProgressionConfig config, int seed = 17)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _seed = seed;
            _cap = config.Caps.Length == 0 ? int.MaxValue : config.FirstCap;
            for (int i = 0; i < PlayerDeviceRoster.MaxPlayers; i++)
            {
                _upgrades[i] = new PlayerUpgrades();
            }
        }

        public ProgressionConfig Config => _config;

        /// <summary>0 until the lessons of the first stage are learned; one choice for each level (N323).</summary>
        public int Level { get; private set; }
        public int Memory { get; private set; }
        public int TotalMemoryEarned { get; private set; }

        /// <summary>The highest level there will ever be.</summary>
        int Highest => TestingCheats.EffectiveMaxLevel(_config.MaxLevel);

        /// <summary>The highest level for now: bosses along the way raise it. A cap set on the testing page counts instead of it.</summary>
        public int Cap => TestingCheats.LevelCapOverride != 0 ? Highest : Math.Min(Highest, _cap);

        public bool IsMaxLevel => Level >= Cap;

        /// <summary>At the cap of this part of the way, but not at the end: the bar still fills once and waits.</summary>
        public bool IsHeld => IsMaxLevel && Level < Highest;

        public int MemoryForNextLevel => IsMaxLevel && !IsHeld ? 0 : _config.MemoryForLevel(Level);
        public float ProgressFraction => IsMaxLevel && !IsHeld ? 1f : Math.Min(1f, (float)Memory / Math.Max(1, MemoryForNextLevel));

        public event Action<int> LeveledUp;
        public event Action<int, UpgradeKind> UpgradePicked;

        public PlayerUpgrades UpgradesFor(int playerIndex) =>
            playerIndex >= 0 && playerIndex < _upgrades.Length ? _upgrades[playerIndex] : _upgrades[0];

        /// <summary>How many level-up choices are currently waiting for <paramref name="playerIndex"/>.</summary>
        public int PendingCountFor(int playerIndex)
        {
            if (playerIndex < 0 || playerIndex >= _upgrades.Length || _own[playerIndex] != null || OfferFor(playerIndex).Length == 0)
            {
                return 0;
            }

            return Math.Max(0, Level - _upgrades[playerIndex].TotalPicked);
        }

        /// <summary>This player can choose and never has: it still has to be shown to them how (N323).</summary>
        public bool IsFirstChoiceDue(int playerIndex) => PendingCountFor(playerIndex) > 0 && _upgrades[playerIndex].TotalPicked == 0;

        /// <summary>Whoever sets out beyond the first stage has learned what it teaches.</summary>
        public void BeginAtLeast(int level)
        {
            if (Level < level)
            {
                Level = level;
                Memory = 0;
            }
        }

        /// <summary>The active 1-of-3 upgrade offer for <paramref name="playerIndex"/>, or null if none pending.</summary>
        public IReadOnlyList<UpgradeKind> CurrentOfferFor(int playerIndex) =>
            PendingCountFor(playerIndex) > 0 ? OfferFor(playerIndex) : null;

        /// <summary>Someone who joins late chooses as often as the others did. That follows from the level now: nothing to do.</summary>
        public void EnsurePlayerCaughtUp(int playerIndex)
        {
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
            Memory += amount;
            return Grow();
        }

        /// <summary>From now on the party can reach this level. Never goes down again. Returns true if it is news.</summary>
        public bool RaiseCap(int level)
        {
            if (level <= _cap)
            {
                return false;
            }

            _cap = level;
            Grow();
            return true;
        }

        /// <summary>As many levels as the memory is enough for. At a cap one full bar is kept for the time after it.</summary>
        int Grow()
        {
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
                LeveledUp?.Invoke(Level);
            }

            if (IsMaxLevel)
            {
                Memory = Math.Min(Memory, MemoryForNextLevel);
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
            IReadOnlyList<UpgradeKind> offer = CurrentOfferFor(playerIndex);
            if (offer == null || optionIndex < 0 || optionIndex >= offer.Count)
            {
                return false;
            }

            chosen = offer[optionIndex];
            _offers[playerIndex] = null;
            _upgrades[playerIndex].Apply(chosen, _config);
            UpgradePicked?.Invoke(playerIndex, chosen);
            return true;
        }

        /// <summary>For testing: every upgrade as often as it can be chosen. Nothing is left to choose.</summary>
        public void ChooseAll(int playerIndex)
        {
            var all = new int[PlayerUpgrades.All.Length];
            Array.Fill(all, int.MaxValue);
            SetPicks(playerIndex, all);
        }

        /// <summary>For testing: nothing is chosen any more, and there is a choice for every level again.</summary>
        public void ChooseAnew(int playerIndex) => SetPicks(playerIndex, null);

        /// <summary>
        /// On the training ground: these for now, whatever the level, and nothing waits to be chosen meanwhile. What is remembered
        /// (<see cref="Remember"/>) are still their own, until <see cref="StopTryingOut"/> gives them back.
        /// </summary>
        public void TryOut(int playerIndex, int[] picks)
        {
            _own[playerIndex] ??= _upgrades[playerIndex].Picks();
            SetPicks(playerIndex, picks);
        }

        public bool TriesOut(int playerIndex) => _own[playerIndex] != null;

        /// <summary>What this player has really chosen, whatever they are trying out.</summary>
        public int[] OwnPicks(int playerIndex) => _own[playerIndex] ?? _upgrades[playerIndex].Picks();

        public void StopTryingOut()
        {
            for (int i = 0; i < _own.Length; i++)
            {
                if (_own[i] != null)
                {
                    SetPicks(i, _own[i]);
                    _own[i] = null;
                }
            }
        }

        void SetPicks(int playerIndex, int[] picks)
        {
            _upgrades[playerIndex].SetPicks(picks, _config);
            _offers[playerIndex] = null;
        }

        /// <summary>
        /// Restores saved level and memory progress onto a fresh progression instance. A level above the cap of today (a save from
        /// before there were caps) stays: the party only waits until the way has caught up with it.
        /// </summary>
        public void RestoreProgress(int level, int memory)
        {
            Level = Math.Max(0, Math.Min(Highest, level));
            Memory = Math.Max(0, Math.Min(MemoryForNextLevel, memory));
            Grow();
        }

        /// <summary>What the party has now, to come back to.</summary>
        public ProgressSave Remember()
        {
            var picks = new int[_upgrades.Length][];
            for (int i = 0; i < _upgrades.Length; i++)
            {
                picks[i] = OwnPicks(i);
            }

            return new ProgressSave(Level, Memory, TotalMemoryEarned, picks);
        }

        /// <summary>Back to <paramref name="save"/>: later levels, memory and choices are gone, the same choices come again.</summary>
        public void GoBackTo(ProgressSave save)
        {
            RestoreProgress(save.Level, save.Memory);
            TotalMemoryEarned = Math.Max(0, save.TotalMemory);
            for (int i = 0; i < _upgrades.Length; i++)
            {
                _own[i] = null;
                SetPicks(i, i < save.Picks.Length ? save.Picks[i] : null);
            }
        }

        /// <summary>The next three for this player: the same ones as long as they have chosen nothing. Empty when they have everything.</summary>
        UpgradeKind[] OfferFor(int playerIndex)
        {
            if (_offers[playerIndex] != null)
            {
                return _offers[playerIndex];
            }

            PlayerUpgrades current = _upgrades[playerIndex];
            var eligible = new List<UpgradeKind>(PlayerUpgrades.All.Length);
            foreach (UpgradeKind kind in PlayerUpgrades.All)
            {
                if (current.IsEligible(kind, _config))
                {
                    eligible.Add(kind);
                }
            }

            // Deterministic Fisher-Yates shuffle seeded per player & choice so each player gets a fresh varied 1-of-3 hand.
            int state = unchecked(_seed * 31 + playerIndex * 1013 + (current.TotalPicked + 1) * 7919);
            for (int i = eligible.Count - 1; i > 0; i--)
            {
                state = unchecked(state * 1664525 + 1013904223);
                int j = (int)((uint)state % (uint)(i + 1));
                (eligible[i], eligible[j]) = (eligible[j], eligible[i]);
            }

            int count = Math.Min(ChoicesPerOffer, eligible.Count);
            _offers[playerIndex] = eligible.GetRange(0, count).ToArray();
            return _offers[playerIndex];
        }
    }
}
