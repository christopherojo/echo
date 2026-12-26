using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// What the Mill Hare notices about each player, engine-free: which way they run and how they bend, how far round it they have
    /// walked, how long they have kept away, and how long they have been charging a blow.
    /// </summary>
    public sealed class MillHareWatch
    {
        /// <summary>A step longer than this is no step: they were put somewhere (m/s).</summary>
        const float FastestWalk = 40f;
        const float Smooth = 0.1f, ForgetCircle = 2.5f, LeastSpeed = 1.5f;

        sealed class Seen
        {
            public Vector3 At;
            public Vector3 Velocity;
            public float Bend;
            public float Circle;
            public float Far;
            public float Charge;
        }

        readonly Dictionary<int, Seen> _seen = new Dictionary<int, Seen>();

        /// <summary>Ids of the players who hold a charge right now; the owner fills it before every tick.</summary>
        public HashSet<int> Charging { get; } = new HashSet<int>();

        /// <summary>Degrees this player has gone round the Hare lately; the sign is the way round.</summary>
        public float CircleOf(int id) => _seen.TryGetValue(id, out Seen one) ? one.Circle : 0f;

        /// <summary>How long this player has kept far away (s).</summary>
        public float FarOf(int id) => _seen.TryGetValue(id, out Seen one) ? one.Far : 0f;

        /// <summary>How long this player has been charging a blow (s).</summary>
        public float ChargeOf(int id) => _seen.TryGetValue(id, out Seen one) ? one.Charge : 0f;

        public void Clear()
        {
            _seen.Clear();
            Charging.Clear();
        }

        /// <summary>It has answered this player's circles or distance: it starts counting again.</summary>
        public void Forget(int id)
        {
            if (_seen.TryGetValue(id, out Seen one))
            {
                one.Circle = 0f;
                one.Far = 0f;
            }
        }

        /// <param name="stands">The Hare is not moving itself, so a change of bearing is the player's own.</param>
        public void Tick(float dt, IReadOnlyList<BossTarget> players, Vector3 hare, bool stands, float farDistance)
        {
            if (dt <= 0f)
            {
                return;
            }

            foreach (BossTarget player in players)
            {
                if (!player.Alive)
                {
                    _seen.Remove(player.Id);
                    continue;
                }

                Vector3 at = Flat(player.Position);
                if (!_seen.TryGetValue(player.Id, out Seen one))
                {
                    _seen[player.Id] = one = new Seen { At = at };
                }

                Vector3 step = at - one.At;
                if (step.magnitude > FastestWalk * dt)
                {
                    one.Velocity = Vector3.zero;
                    one.Bend = 0f;
                }
                else
                {
                    float share = 1f - Mathf.Exp(-dt / Smooth);
                    Vector3 before = one.Velocity;
                    one.Velocity = Vector3.Lerp(before, step / dt, share);
                    bool runs = before.magnitude > LeastSpeed && one.Velocity.magnitude > LeastSpeed;
                    float bend = runs ? Vector3.SignedAngle(before, one.Velocity, Vector3.up) / dt : 0f;
                    one.Bend = Mathf.Lerp(one.Bend, Mathf.Clamp(bend, -240f, 240f), share);
                    if (stands && (one.At - hare).sqrMagnitude > 1f && (at - hare).sqrMagnitude > 1f)
                    {
                        one.Circle += Vector3.SignedAngle(one.At - hare, at - hare, Vector3.up);
                    }
                }

                one.Circle *= Mathf.Exp(-dt / ForgetCircle);
                one.Far = (at - hare).magnitude > farDistance ? one.Far + dt : 0f;
                one.Charge = Charging.Contains(player.Id) ? one.Charge + dt : 0f;
                one.At = at;
            }
        }

        /// <summary>Where a player will be after this long if they go on as they do, along the bend they are running.</summary>
        /// <param name="share">How much of it to believe (0 to 1).</param>
        public Vector3 Ahead(BossTarget player, float time, float share)
        {
            Vector3 at = Flat(player.Position);
            if (time <= 0f || !_seen.TryGetValue(player.Id, out Seen one) || one.Velocity.magnitude < LeastSpeed)
            {
                return at;
            }

            // A bent path is a piece of a circle: its chord points half the bend further round, and is a little shorter.
            float half = Mathf.Clamp(one.Bend * time * 0.5f, -80f, 80f);
            float rad = Mathf.Abs(half) * Mathf.Deg2Rad;
            float shorter = rad > 0.01f ? Mathf.Sin(rad) / rad : 1f;
            return at + Quaternion.AngleAxis(half, Vector3.up) * one.Velocity * (time * shorter * share);
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
