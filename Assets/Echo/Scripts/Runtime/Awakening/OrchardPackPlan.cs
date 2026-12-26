using System;
using System.Collections.Generic;
using Echo.Bosses;
using UnityEngine;

namespace Echo.Awakening
{
    public enum OrchardKind
    {
        /// <summary>A Lunger.</summary>
        Blade,

        /// <summary>A Spitter.</summary>
        Shooter,

        /// <summary>A Pipback. It chooses its own ways; here it only counts.</summary>
        Roller,
    }

    /// <summary>One enemy as the others see it (x, z).</summary>
    public readonly struct OrchardFoe
    {
        public readonly int Id;
        public readonly OrchardKind Kind;
        public readonly Vector2 At;

        /// <summary>It has just been struck.</summary>
        public readonly bool Struck;

        /// <summary>It walks, and isn't in the middle of a blow.</summary>
        public readonly bool Free;

        public OrchardFoe(int id, OrchardKind kind, Vector2 at, bool struck = false, bool free = true)
        {
            Id = id;
            Kind = kind;
            At = at;
            Struck = struck;
            Free = free;
        }
    }

    /// <summary>What one enemy is to do now.</summary>
    public readonly struct OrchardOrder
    {
        public readonly int Foe;

        /// <summary>Whom it goes for.</summary>
        public readonly int Player;

        /// <summary>It goes here first, before it strikes at anybody.</summary>
        public readonly Vector2? Place;

        /// <summary>It may strike although another one does.</summary>
        public readonly bool Covers;

        public OrchardOrder(int foe, int player, bool covers = false, Vector2? place = null)
        {
            Foe = foe;
            Player = player;
            Covers = covers;
            Place = place;
        }
    }

    /// <summary>
    /// How the enemies in the orchard work together against two players, engine-free. They share the two out evenly, so nobody stands
    /// idle. When one of them is struck, a blade that has time runs round to the striker's back: one's partner has to keep it off. Whoever
    /// shoots aims at the player with fewer of them close by, so at most two are ever at the same one.
    /// </summary>
    public sealed class OrchardPackPlan
    {
        const float There = 0.8f;

        readonly OrchardPackConfig _config;
        readonly Dictionary<int, int> _preyOf = new Dictionary<int, int>();
        readonly List<OrchardOrder> _orders = new List<OrchardOrder>();
        readonly List<int> _gone = new List<int>();
        float _time;
        float _rest;
        bool _arrived;
        Vector2 _away;

        public OrchardPackPlan(OrchardPackConfig config)
        {
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
        }

        /// <summary>Who is running to whose back, or is there.</summary>
        public int? Coverer { get; private set; }
        public int Victim { get; private set; } = -1;

        /// <summary>It set off this tick.</summary>
        public bool SetsOffThisTick { get; private set; }

        /// <summary>The orders for this moment. None while fewer than two players stand.</summary>
        public IReadOnlyList<OrchardOrder> Tick(float deltaTime, IReadOnlyList<OrchardFoe> foes, IReadOnlyList<BossTarget> players)
        {
            _orders.Clear();
            SetsOffThisTick = false;
            _rest -= deltaTime;
            int standing = 0;
            foreach (BossTarget player in players)
            {
                standing += player.Alive ? 1 : 0;
            }

            if (standing < 2)
            {
                _preyOf.Clear();
                Coverer = null;
                return _orders;
            }

            Forget(foes, players);
            Share(foes, players);
            Cover(deltaTime, foes, players);
            foreach (OrchardFoe foe in foes)
            {
                if (foe.Id == Coverer)
                {
                    Vector2 behind = At(players, Victim) + _away * _config.CoverRadius;
                    _orders.Add(new OrchardOrder(foe.Id, Victim, true, _arrived ? (Vector2?)null : behind));
                }
                else if (foe.Kind == OrchardKind.Shooter)
                {
                    // It keeps to whom it has while they have no more on them than the other: its aim must not flit to and fro.
                    int emptiest = Emptiest(foes, players, foe.At);
                    if (!_preyOf.TryGetValue(foe.Id, out int prey) || Count(foes, prey) > Count(foes, emptiest))
                    {
                        _preyOf[foe.Id] = prey = emptiest;
                    }

                    _orders.Add(new OrchardOrder(foe.Id, prey));
                }
                else
                {
                    _orders.Add(new OrchardOrder(foe.Id, _preyOf[foe.Id]));
                }
            }

            return _orders;
        }

        void Forget(IReadOnlyList<OrchardFoe> foes, IReadOnlyList<BossTarget> players)
        {
            _gone.Clear();
            foreach (KeyValuePair<int, int> pair in _preyOf)
            {
                if (Find(foes, pair.Key) < 0 || !IsAlive(players, pair.Value))
                {
                    _gone.Add(pair.Key);
                }
            }

            foreach (int id in _gone)
            {
                _preyOf.Remove(id);
            }

            if (Coverer.HasValue && (Find(foes, Coverer.Value) < 0 || !IsAlive(players, Victim)))
            {
                Stop();
            }
        }

        /// <summary>Each goes for the player with fewer of them, and one changes over when it has become uneven.</summary>
        void Share(IReadOnlyList<OrchardFoe> foes, IReadOnlyList<BossTarget> players)
        {
            foreach (OrchardFoe foe in foes)
            {
                if (foe.Kind != OrchardKind.Shooter && !_preyOf.ContainsKey(foe.Id))
                {
                    _preyOf[foe.Id] = Emptiest(foes, players, foe.At);
                }
            }

            foreach (OrchardFoe foe in foes)
            {
                if (foe.Kind == OrchardKind.Shooter || !foe.Free || foe.Id == Coverer)
                {
                    continue;
                }

                int other = Emptiest(foes, players, foe.At);
                if (Count(foes, _preyOf[foe.Id]) - Count(foes, other) >= 2)
                {
                    _preyOf[foe.Id] = other;
                    return;
                }
            }
        }

        void Cover(float deltaTime, IReadOnlyList<OrchardFoe> foes, IReadOnlyList<BossTarget> players)
        {
            if (Coverer.HasValue)
            {
                _time += deltaTime;
                Vector2 at = foes[Find(foes, Coverer.Value)].At;
                if (!_arrived && (_time >= _config.CoverRun || Vector2.Distance(at, At(players, Victim) + _away * _config.CoverRadius) <= There))
                {
                    _arrived = true;
                    _time = 0f;
                }
                else if (_arrived && _time >= _config.CoverStay)
                {
                    Stop();
                }

                return;
            }

            if (_rest > 0f)
            {
                return;
            }

            foreach (OrchardFoe struck in foes)
            {
                if (!struck.Struck)
                {
                    continue;
                }

                int striker = Nearest(players, struck.At);
                int best = -1;
                float near = float.MaxValue;
                foreach (OrchardFoe foe in foes)
                {
                    float far = Vector2.Distance(foe.At, struck.At);
                    if (foe.Kind == OrchardKind.Blade && foe.Free && foe.Id != struck.Id && !foe.Struck && far < near)
                    {
                        best = foe.Id;
                        near = far;
                    }
                }

                if (best < 0)
                {
                    continue;
                }

                Coverer = best;
                Victim = striker;
                Vector2 away = At(players, striker) - struck.At;
                _away = away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.up;
                _time = 0f;
                _arrived = false;
                SetsOffThisTick = true;
                return;
            }
        }

        void Stop()
        {
            Coverer = null;
            Victim = -1;
            _rest = _config.CoverRest;
        }

        /// <summary>How many that fight up close go for this player.</summary>
        int Count(IReadOnlyList<OrchardFoe> foes, int player)
        {
            int count = 0;
            foreach (OrchardFoe foe in foes)
            {
                if (foe.Kind != OrchardKind.Shooter && (foe.Id == Coverer ? Victim == player : _preyOf.TryGetValue(foe.Id, out int prey) && prey == player))
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>Whoever has the fewest close by; of two the same, the nearer one.</summary>
        int Emptiest(IReadOnlyList<OrchardFoe> foes, IReadOnlyList<BossTarget> players, Vector2 from)
        {
            int best = -1, fewest = int.MaxValue;
            float near = float.MaxValue;
            foreach (BossTarget player in players)
            {
                if (!player.Alive)
                {
                    continue;
                }

                int count = Count(foes, player.Id);
                float far = Vector2.Distance(from, Flat(player.Position));
                if (count < fewest || count == fewest && far < near)
                {
                    best = player.Id;
                    fewest = count;
                    near = far;
                }
            }

            return best;
        }

        static int Nearest(IReadOnlyList<BossTarget> players, Vector2 from)
        {
            int best = -1;
            float near = float.MaxValue;
            foreach (BossTarget player in players)
            {
                float far = Vector2.Distance(from, Flat(player.Position));
                if (player.Alive && far < near)
                {
                    best = player.Id;
                    near = far;
                }
            }

            return best;
        }

        static int Find(IReadOnlyList<OrchardFoe> foes, int id)
        {
            for (int i = 0; i < foes.Count; i++)
            {
                if (foes[i].Id == id)
                {
                    return i;
                }
            }

            return -1;
        }

        static bool IsAlive(IReadOnlyList<BossTarget> players, int id)
        {
            foreach (BossTarget player in players)
            {
                if (player.Id == id)
                {
                    return player.Alive;
                }
            }

            return false;
        }

        static Vector2 At(IReadOnlyList<BossTarget> players, int id)
        {
            foreach (BossTarget player in players)
            {
                if (player.Id == id)
                {
                    return Flat(player.Position);
                }
            }

            return Vector2.zero;
        }

        static Vector2 Flat(Vector3 position) => new Vector2(position.x, position.z);
    }
}
