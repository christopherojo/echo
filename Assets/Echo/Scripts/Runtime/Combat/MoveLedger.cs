using System.Collections.Generic;
using Echo.Session;
using UnityEngine;

namespace Echo.Combat
{
    /// <summary>What a guard can do: seven attacks, then three habits.</summary>
    public enum GuardMove
    {
        /// <summary>A whole light combo counts once, however many of its cuts land.</summary>
        LightCombo,

        /// <summary>The heavy button, held for less than half a second.</summary>
        Heavy,
        ChargedHeavy,
        JumpingHeavy,
        RollingLunge,
        DashSlash,
        Aerial,
        Parry,

        /// <summary>A roll while an enemy close by winds up.</summary>
        Roll,

        /// <summary>A planted echo, when it plays.</summary>
        Echo,
    }

    /// <summary>
    /// What each player did on the whole way, engine-free: counted per player and stage, handed out as shares (docs/design/enemies/old-capital.md,
    /// "How your moves are counted"). Every stage weighs the same, however long it was. It lives across scenes and starts afresh on the
    /// title screen. Nothing here runs by the frame: a move counts itself when it happens.
    /// </summary>
    public sealed class MoveLedger
    {
        public const int Players = PlayerDeviceRoster.MaxPlayers;
        public const int Attacks = 7;
        public const int Moves = 10;

        /// <summary>A roll counts only while something within this distance (m) winds up.</summary>
        public const float RollReach = 6f;

        /// <summary>Below this many counted moves the rest is filled up with the guard's school.</summary>
        public const int Enough = 60;

        static readonly GuardMove[] School = { GuardMove.LightCombo, GuardMove.Heavy, GuardMove.DashSlash, GuardMove.Parry };

        static MoveLedger _current;

        readonly List<Stage> _stages = new List<Stage>();
        readonly int[] _lastBlow = new int[Players];
        readonly int[] _lastCombo = new int[Players];
        Stage _stage;

        public MoveLedger() => BeginStage(string.Empty);

        /// <summary>The one that runs along with the campaign.</summary>
        public static MoveLedger Current => _current ??= new MoveLedger();

        public static bool IsAttack(GuardMove move) => (int)move < Attacks;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear() => _current = null;

        /// <summary>From here on moves count for this stage. One that was already begun goes on where it was.</summary>
        public void BeginStage(string name)
        {
            _stage = _stages.Find(stage => stage.Name == name);
            if (_stage == null)
            {
                _stage = new Stage(name);
                _stages.Add(_stage);
            }

            // A new scene has new swords, and their swings are numbered from the start again.
            for (int i = 0; i < Players; i++)
            {
                _lastBlow[i] = _lastCombo[i] = int.MinValue;
            }
        }

        /// <summary>A blow landed on an enemy or on its shield. The same swing may report as often as it likes: it counts once.</summary>
        /// <param name="swing">The number of the swing (<see cref="SwingHitbox.SwingId"/>).</param>
        public void CountBlow(int player, in HitInfo hit, int swing)
        {
            if (player < 0 || player >= Players || hit.IsEcho || _lastBlow[player] == swing || !TryName(hit, out GuardMove move))
            {
                return;
            }

            _lastBlow[player] = swing;
            if (move == GuardMove.LightCombo)
            {
                int combo = swing - Mathf.Max(0, hit.StepIndex);
                if (_lastCombo[player] == combo)
                {
                    return;
                }

                _lastCombo[player] = combo;
            }

            Count(player, move);
        }

        public void CountParry(int player) => Count(player, GuardMove.Parry);

        public void CountRoll(int player) => Count(player, GuardMove.Roll);

        public void CountEcho(int player) => Count(player, GuardMove.Echo);

        /// <summary>For anything that knows by itself what was done.</summary>
        public void Count(int player, GuardMove move, int times = 1)
        {
            if (player >= 0 && player < Players)
            {
                _stage.Counts[player, (int)move] += times;
            }
        }

        /// <summary>Which of the guard's attacks a blow was.</summary>
        public static bool TryName(in HitInfo hit, out GuardMove move)
        {
            switch (hit.Kind)
            {
                case AttackKind.Light: move = GuardMove.LightCombo; return true;
                case AttackKind.Heavy: move = hit.ChargeLevel > 0 ? GuardMove.ChargedHeavy : GuardMove.Heavy; return true;
                case AttackKind.Aerial: move = GuardMove.Aerial; return true;
                case AttackKind.Dash: move = GuardMove.DashSlash; return true;
                case AttackKind.AerialHeavy: move = GuardMove.JumpingHeavy; return true;
                case AttackKind.DashHeavy: move = GuardMove.RollingLunge; return true;
                default: move = default; return false;
            }
        }

        /// <summary>How often a player did this on the whole way.</summary>
        public int Times(int player, GuardMove move)
        {
            if (player >= Players)
            {
                return 0;
            }

            int times = 0;
            foreach (Stage stage in _stages)
            {
                times += stage.Counts[player, (int)move];
            }

            return times;
        }

        /// <summary>Everything a player did on the whole way.</summary>
        public int Total(int player)
        {
            int total = 0;
            foreach (Stage stage in _stages)
            {
                total += stage.Total(player);
            }

            return total;
        }

        /// <summary>
        /// The share of each <see cref="GuardMove"/> in what this player does; together they are 1. The stages are averaged, those in which the
        /// player did nothing left out. Who has done too little yet is taken for somebody fresh from the guard's school.
        /// </summary>
        public float[] Shares(int player)
        {
            var shares = new float[Moves];
            int stages = 0;
            foreach (Stage stage in _stages)
            {
                int total = stage.Total(player);
                if (total == 0)
                {
                    continue;
                }

                stages++;
                for (int i = 0; i < Moves; i++)
                {
                    shares[i] += stage.Counts[player, i] / (float)total;
                }
            }

            float known = Mathf.Min(1f, Total(player) / (float)Enough);
            for (int i = 0; i < Moves; i++)
            {
                shares[i] = stages > 0 ? shares[i] / stages * known : 0f;
            }

            foreach (GuardMove move in School)
            {
                shares[(int)move] += (1f - known) / School.Length;
            }

            return shares;
        }

        sealed class Stage
        {
            public readonly string Name;
            public readonly int[,] Counts = new int[Players, Moves];

            public Stage(string name) => Name = name;

            public int Total(int player)
            {
                int total = 0;
                for (int i = 0; i < Moves; i++)
                {
                    total += Counts[player, i];
                }

                return total;
            }
        }
    }
}
