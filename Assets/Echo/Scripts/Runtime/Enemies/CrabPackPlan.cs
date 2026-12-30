using System.Collections.Generic;
using Echo.Bosses;
using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>One crab as the pack sees it (x, z).</summary>
    public readonly struct PackCrab
    {
        public readonly int Id;
        public readonly Vector2 At;

        /// <summary>On its back, and for how much longer (s).</summary>
        public readonly bool Down;
        public readonly float DownLeft;

        /// <summary>It walks, and isn't in the middle of a blow.</summary>
        public readonly bool Free;

        public PackCrab(int id, Vector2 at, bool down = false, float downLeft = 0f, bool free = true)
        {
            Id = id;
            At = at;
            Down = down;
            DownLeft = downLeft;
            Free = free;
        }
    }

    /// <summary>What one crab is to do now.</summary>
    public readonly struct PackOrder
    {
        public readonly int Crab;

        /// <summary>Whom it goes for.</summary>
        public readonly int Player;

        /// <summary>It goes here first, before it strikes at anybody.</summary>
        public readonly Vector2? Place;
        public readonly float Haste;

        /// <summary>It may strike although the other one does.</summary>
        public readonly bool Paired;

        public PackOrder(int crab, int player, bool paired, Vector2? place = null, float haste = 1f)
        {
            Crab = crab;
            Player = player;
            Paired = paired;
            Place = place;
            Haste = haste;
        }
    }

    /// <summary>
    /// How a pair of quay crabs works together against two players, engine-free. For a while each keeps to a player of its own;
    /// then both go for one of them, the first from the front and the second round to their back. When one is thrown on its
    /// back, the other runs over and heaves it up again, unless somebody stops it on the way. Against three or four only two of them go for
    /// one together; the rest keep to players of their own, and whoever was left alone longest is next.
    /// </summary>
    public sealed class CrabPackPlan
    {
        const int Nobody = int.MinValue;

        readonly CrabPackConfig _config;
        readonly List<PackOrder> _orders = new List<PackOrder>();
        readonly Dictionary<int, float> _down = new Dictionary<int, float>();
        readonly Dictionary<int, int> _own = new Dictionary<int, int>();
        readonly BossPrey _prey = new BossPrey();
        readonly List<int> _others = new List<int>();
        bool _many;
        float _time;
        float _rest;
        int _front = Nobody;
        int _flank = Nobody;
        int _helper = Nobody;
        int _fallen = Nobody;
        bool _behind;

        public CrabPackPlan(CrabPackConfig config) => _config = config;

        /// <summary>Both go for one player.</summary>
        public bool Pincer { get; private set; }

        /// <summary>Whom; also whom they went for last.</summary>
        public int Victim { get; private set; } = Nobody;

        /// <summary>The crab that sets off to help another now, and the one that is heaved over now; null for none.</summary>
        public int? Calls { get; private set; }
        public int? Raised { get; private set; }

        /// <summary>One tick. Nothing against a single player.</summary>
        public IReadOnlyList<PackOrder> Tick(float deltaTime, IReadOnlyList<PackCrab> crabs, IReadOnlyList<BossTarget> players)
        {
            _orders.Clear();
            Calls = Raised = null;
            _rest = Mathf.Max(0f, _rest - deltaTime);
            int standing = 0;
            foreach (BossTarget player in players)
            {
                standing += player.Alive ? 1 : 0;
            }

            _many = standing > 2;
            if (standing < 2 || crabs.Count == 0)
            {
                Pincer = false;
                _time = 0f;
                _helper = _fallen = Nobody;
                _own.Clear();
                return _orders;
            }

            Help(deltaTime, crabs, players);
            int up = 0;
            foreach (PackCrab crab in crabs)
            {
                up += crab.Down || crab.Id == _helper || Pincer && !InPincer(crab.Id) ? 0 : 1;
            }

            _time += deltaTime;
            if (Pincer ? up < 2 || _time >= _config.PincerTime || !Find(players, Victim, out _) : up >= 2 && _time >= _config.ApartTime)
            {
                Turn(crabs, players);
            }

            foreach (PackCrab crab in crabs)
            {
                if (crab.Down || crab.Id == _helper)
                {
                    continue;
                }

                if (Pincer && InPincer(crab.Id))
                {
                    Close(crab, crabs, players);
                }
                else
                {
                    _orders.Add(new PackOrder(crab.Id, Own(crab, players), paired: false));
                }
            }

            return _orders;
        }

        // ---- Whom ---------------------------------------------------------------------------------------------------------

        /// <summary>It goes for the one they are after together: everyone of them against two, a pair against more.</summary>
        bool InPincer(int crab) => !_many || crab == _front || crab == _flank;

        /// <summary>
        /// Whom one of those that shoot aims at while the crabs are after somebody: somebody else, so nobody has three on them. Of several the
        /// ones no crab has come first, and each that shoots takes another. Null if nobody else stands.
        /// </summary>
        /// <param name="place">The how manieth of those that shoot, from 0.</param>
        public int? AimOf(int place, IReadOnlyList<BossTarget> players)
        {
            _others.Clear();
            for (int had = 0; had < 2; had++)
            {
                foreach (BossTarget player in players)
                {
                    if (player.Alive && player.Id != Victim && _own.ContainsValue(player.Id) == (had == 1))
                    {
                        _others.Add(player.Id);
                    }
                }
            }

            return _others.Count > 0 ? _others[place % _others.Count] : (int?)null;
        }

        void Turn(IReadOnlyList<PackCrab> crabs, IReadOnlyList<BossTarget> players)
        {
            _time = 0f;
            _behind = false;
            _own.Clear();
            Pincer = !Pincer;
            if (!Pincer)
            {
                return;
            }

            // The other one this time; of three or four whoever helps somebody up, or was left alone longest.
            int last = Victim;
            if (BossPrey.Helps(players, out int helper))
            {
                Victim = helper;
            }
            else if (_many)
            {
                Victim = _prey.LeftAlone(players, Middle(crabs), out BossTarget next) ? next.Id : last;
            }
            else
            {
                foreach (BossTarget player in players)
                {
                    if (player.Alive && (player.Id != last || !Find(players, Victim, out _)))
                    {
                        Victim = player.Id;
                        break;
                    }
                }
            }

            _prey.Had(Victim);
            Find(players, Victim, out Vector2 at);
            _front = NearestTo(at, crabs, Nobody);
            _flank = NearestTo(at, crabs, _front);
        }

        /// <summary>The crab on its feet that is nearest to this place, but not this one.</summary>
        int NearestTo(Vector2 at, IReadOnlyList<PackCrab> crabs, int but)
        {
            int found = Nobody;
            float nearest = float.MaxValue;
            foreach (PackCrab crab in crabs)
            {
                float away = (crab.At - at).magnitude;
                if (!crab.Down && crab.Id != but && away < nearest)
                {
                    nearest = away;
                    found = crab.Id;
                }
            }

            return found;
        }

        static Vector2 Middle(IReadOnlyList<PackCrab> crabs)
        {
            Vector2 sum = Vector2.zero;
            foreach (PackCrab crab in crabs)
            {
                sum += crab.At;
            }

            return sum / Mathf.Max(1, crabs.Count);
        }

        /// <summary>
        /// The nearest player no other crab has yet; of three or four whoever was left alone longest, and not the one the pair is after. It stays
        /// with them for this while.
        /// </summary>
        int Own(in PackCrab crab, IReadOnlyList<BossTarget> players)
        {
            if (_own.TryGetValue(crab.Id, out int mine) && Find(players, mine, out _))
            {
                return mine;
            }

            float best = float.MaxValue;
            foreach (BossTarget player in players)
            {
                if (!player.Alive)
                {
                    continue;
                }

                float away = (Flat(player.Position) - crab.At).magnitude + (_many ? _prey.TurnOf(player.Id) * 100f : 0f);
                foreach (KeyValuePair<int, int> other in _own)
                {
                    away += other.Key != crab.Id && other.Value == player.Id ? _many ? 1e6f : 100f : 0f;
                }

                away += _many && Pincer && player.Id == Victim ? 1e7f : 0f;
                if (away < best)
                {
                    best = away;
                    mine = player.Id;
                }
            }

            _own[crab.Id] = mine;
            _prey.Had(mine);
            return mine;
        }

        /// <summary>From the front, or round to the back and then in.</summary>
        void Close(in PackCrab crab, IReadOnlyList<PackCrab> crabs, IReadOnlyList<BossTarget> players)
        {
            Find(players, Victim, out Vector2 at);
            Vector2 front = default;
            bool hasFront = false;
            foreach (PackCrab other in crabs)
            {
                if (other.Id == _front)
                {
                    front = other.At;
                    hasFront = true;
                }
            }

            if (crab.Id == _front || !hasFront || _behind)
            {
                _orders.Add(new PackOrder(crab.Id, Victim, paired: true));
                return;
            }

            Vector2 off = crab.At - at;
            _behind = _time >= _config.FlankMost || Vector2.Angle(off, at - front) <= _config.FlankWithin && off.magnitude <= _config.FlankRadius + 0.6f;
            _orders.Add(_behind ? new PackOrder(crab.Id, Victim, paired: true)
                : new PackOrder(crab.Id, Victim, paired: false, Round(crab.At, at, front, _config.FlankRadius), _config.FlankHaste));
        }

        /// <summary>The next step on the way round somebody, to the side of them away from <paramref name="front"/>: never through them.</summary>
        public static Vector2 Round(Vector2 from, Vector2 somebody, Vector2 front, float radius)
        {
            const float Stride = 50f;
            Vector2 off = from - somebody, back = somebody - front;
            if (off.sqrMagnitude < 0.01f || back.sqrMagnitude < 0.01f)
            {
                return somebody + (back.sqrMagnitude < 0.01f ? Vector2.up : back.normalized) * radius;
            }

            float turn = Mathf.Clamp(Vector2.SignedAngle(off, back), -Stride, Stride) * Mathf.Deg2Rad;
            Vector2 way = off.normalized;
            return somebody + new Vector2(way.x * Mathf.Cos(turn) - way.y * Mathf.Sin(turn), way.x * Mathf.Sin(turn) + way.y * Mathf.Cos(turn)) * radius;
        }

        // ---- Up again -----------------------------------------------------------------------------------------------------

        void Help(float deltaTime, IReadOnlyList<PackCrab> crabs, IReadOnlyList<BossTarget> players)
        {
            foreach (PackCrab crab in crabs)
            {
                _down.TryGetValue(crab.Id, out float so);
                _down[crab.Id] = crab.Down ? so + deltaTime : 0f;
            }

            bool helps = Find(crabs, _helper, out PackCrab helper) && helper.Free && !helper.Down;
            bool lies = Find(crabs, _fallen, out PackCrab fallen) && fallen.Down && fallen.DownLeft > _config.HelpLeast;
            if (!helps || !lies)
            {
                _helper = _fallen = Nobody;
                if (_rest > 0f || !Choose(crabs, out helper, out fallen))
                {
                    return;
                }

                _helper = helper.Id;
                _fallen = fallen.Id;
                Calls = _helper;
            }

            if ((helper.At - fallen.At).magnitude <= _config.HelpReach)
            {
                Raised = _fallen;
                _helper = _fallen = Nobody;
                _rest = _config.HelpRest;
                return;
            }

            _orders.Add(new PackOrder(helper.Id, Own(helper, players), paired: false, fallen.At, _config.HelpHaste));
        }

        bool Choose(IReadOnlyList<PackCrab> crabs, out PackCrab helper, out PackCrab fallen)
        {
            helper = fallen = default;
            foreach (PackCrab down in crabs)
            {
                if (!down.Down || down.DownLeft <= _config.HelpLeast || _down[down.Id] < _config.HelpAfter)
                {
                    continue;
                }

                float nearest = float.MaxValue;
                foreach (PackCrab other in crabs)
                {
                    float away = (other.At - down.At).magnitude;
                    if (other.Free && !other.Down && away < nearest)
                    {
                        nearest = away;
                        helper = other;
                        fallen = down;
                    }
                }

                if (nearest < float.MaxValue)
                {
                    return true;
                }
            }

            return false;
        }

        // -------------------------------------------------------------------------------------------------------------------

        static bool Find(IReadOnlyList<PackCrab> crabs, int id, out PackCrab found)
        {
            foreach (PackCrab crab in crabs)
            {
                if (crab.Id == id)
                {
                    found = crab;
                    return true;
                }
            }

            found = default;
            return false;
        }

        /// <summary>Where this player is, if they stand.</summary>
        static bool Find(IReadOnlyList<BossTarget> players, int id, out Vector2 at)
        {
            foreach (BossTarget player in players)
            {
                if (player.Id == id && player.Alive)
                {
                    at = Flat(player.Position);
                    return true;
                }
            }

            at = default;
            return false;
        }

        static Vector2 Flat(Vector3 at) => new Vector2(at.x, at.z);
    }
}
