using System.Collections.Generic;
using Echo.Combat;
using Echo.Enemies;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// Lesser foes that join a boss's fight against two players. The boss runs them over like anybody else in its way, and they
    /// go when it falls or when the party does.
    /// </summary>
    public sealed class BossHerd
    {
        static readonly Color Glow = new Color(0.62f, 0.4f, 1f);

        readonly Enemy _kind;
        readonly Vector3[] _places;
        readonly Material _shards;
        readonly List<Enemy> _living = new List<Enemy>();
        readonly HashSet<Enemy> _trampled = new HashSet<Enemy>();
        int _calls;

        public BossHerd(Enemy kind, Vector3[] places, Material shards)
        {
            _kind = kind;
            _places = places;
            _shards = shards;
        }

        public IReadOnlyList<Enemy> Living => _living;

        /// <summary>How many of them the boss has run over, for tests.</summary>
        public int Trampled { get; private set; }

        /// <summary>One more at a time from the third fighter on, not more: the floor stays open (D62).</summary>
        public static int OneMore(int players) => Mathf.Min(1, Difficulty.BeyondTwo(players));

        /// <summary>So many come, as far as there are places for them. Each time they are called they have less memory to give: a long fight is no harvest (N325).</summary>
        /// <param name="more">So many on top of what come for two (<see cref="OneMore"/>).</param>
        public void Call(int count, IReadOnlyList<PlayerController> players, int more = 0)
        {
            float share = Difficulty.ShareOf(count, count + more) / ++_calls;
            count += more;
            for (int i = 0; i < Mathf.Min(count, _places.Length); i++)
            {
                Enemy one = Object.Instantiate(_kind, _places[i], Quaternion.Euler(0f, 180f, 0f));
                one.name = _kind.name;
                one.Initialize(players, alert: true);
                one.GivesMemory = PartyReturn.IsFirstTry;
                one.MemoryShare = share;
                Burst(_places[i], 22);
                _living.Add(one);
            }
        }

        /// <summary>A new run: each can be run over once more.</summary>
        public void NextRun() => _trampled.Clear();

        /// <summary>The boss runs this way, over whoever is less than so far ahead of it and beside its line.</summary>
        public void Trample(Vector2 from, Vector2 ahead, float reach, float halfWidth, float damage)
        {
            foreach (Enemy one in _living)
            {
                if (one == null || one.IsDead)
                {
                    continue;
                }

                Vector2 off = new Vector2(one.transform.position.x, one.transform.position.z) - from;
                float along = Vector2.Dot(off, ahead);
                if (along > -1f && along < reach && Mathf.Abs(off.x * ahead.y - off.y * ahead.x) < halfWidth && _trampled.Add(one))
                {
                    Trampled++;
                    one.ReceiveHit(new HitInfo(damage, AttackKind.Heavy, -1, new Vector3(ahead.x, 0f, ahead.y), 0.05f));
                }
            }
        }

        public void ForgetDead() => _living.RemoveAll(one => one == null || one.IsDead);

        public void Dismiss()
        {
            foreach (Enemy one in _living)
            {
                if (one != null)
                {
                    Burst(one.transform.position, 16);
                    Object.Destroy(one.gameObject);
                }
            }

            _living.Clear();
        }

        void Burst(Vector3 at, int count) => ShardBurst.Spawn(_shards, at + Vector3.up * 0.9f, Vector3.up, Glow, Color.white, count, 5f, 0.2f);
    }
}
