using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>Bosses they have beaten on the way, in the order they met them.</summary>
    public enum KeeperPastKind
    {
        /// <summary>Leaps on whoever it looks at.</summary>
        Hare,

        /// <summary>One round swing of his hook. Can be parried.</summary>
        GuardLord,

        /// <summary>Sweeps low over the floor in a straight line.</summary>
        Ray,

        /// <summary>Lowers its head and charges a straight line.</summary>
        Stag,

        /// <summary>Charges, and bends its way a little after them.</summary>
        Ram,

        /// <summary>Rolls after them for a while.</summary>
        Pangolin,

        /// <summary>Stands off and lets its light go across the floor.</summary>
        Heron,

        /// <summary>Runs up and bites. Can be parried.</summary>
        Hound,
    }

    /// <summary>
    /// An echo of a boss they have beaten, engine-free: it comes out of the air, does one thing of its own, and is gone. It has no health and
    /// nobody can strike it; a parry breaks it.
    /// </summary>
    public sealed class KeeperPast
    {
        /// <summary>It takes shape in so long, and is gone so long after its blow (s).</summary>
        public const float Comes = 0.5f, Goes = 0.55f;

        /// <summary>The Pangolin's ball and the others' bodies are drawn at so much of their size: the great echo fights here as well.</summary>
        public const float BallSize = 0.68f;

        /// <summary>So much floor (m) it gives up to come from where they see it.</summary>
        const float Unseen = 9f;

        /// <summary>Several of them stand at least so far from each other (m).</summary>
        const float Apart = 4.5f;

        const float LordReach = 3.3f, HoundReach = 2.4f, Crouches = 0.55f, BeamTurn = 78f, BodyReach = 0.25f, LordSpeed = 4.6f, HoundSpeed = 12f;

        readonly HashSet<int> _caught = new HashSet<int>();
        readonly float _radius, _sweep, _stands;
        Vector2 _from;
        Vector2 _aim;
        float _ends = float.MaxValue;

        /// <param name="turn">Which side it comes from (0 to 1): the first one from there with enough floor, and one they can see: the camera looks north, so behind them is the edge of the picture.</param>
        /// <param name="waits">It stands there for so much longer before it winds up: others are there that come before it (s).</param>
        /// <param name="strikes">So much of its damage it does (share).</param>
        /// <param name="goes">So long is its way, for those that run, roll and fly (share).</param>
        /// <param name="others">They are there already: it comes from somewhere else.</param>
        public KeeperPast(int number, KeeperPastKind kind, int target, Vector2 at, float turn, float radius, float waits = 0f, float strikes = 1f, float goes = 1f, IReadOnlyList<KeeperPast> others = null)
        {
            Damage = strikes;
            Takes = Lasts(kind) * (Speed(kind) > 0f ? goes : 1f);
            _stands = Comes + Mathf.Max(0f, waits);
            Number = number;
            Kind = kind;
            TargetId = target;
            _radius = radius;
            _sweep = turn < 0.5f ? 1f : -1f;
            float far = FarOff(kind), most = float.MinValue;
            for (int i = 0; i < 16; i++)
            {
                Vector2 way = Way(turn * 360f + i * 22.5f), place = Vector2.ClampMagnitude(at + way * far, radius - 1.2f);
                Vector2 off = place - at;
                float worth = Mathf.Min(off.magnitude, far) - 0.03f * i - Unseen * Mathf.Max(0f, -off.y / Mathf.Max(1f, off.magnitude) - 0.1f);
                for (int other = 0; others != null && other < others.Count; other++)
                {
                    worth -= Mathf.Max(0f, Apart - (place - others[other].At).magnitude) * 1.5f;
                }

                if (worth > most)
                {
                    most = worth;
                    At = place;
                }
            }

            _from = At;
            _aim = at;
            Heading = HeadingOf(at - At);
            BlowAt = kind == KeeperPastKind.Hound ? float.MaxValue : _stands + Winds(kind);
        }

        public int Number { get; }
        public KeeperPastKind Kind { get; }
        public int TargetId { get; private set; }
        public Vector2 At { get; private set; }
        public float Heading { get; private set; }

        /// <summary>How much of its usual damage it does, and how long its way takes at most (s).</summary>
        public float Damage { get; }
        public float Takes { get; }

        /// <summary>How high it is off the floor (m).</summary>
        public float Height { get; private set; }
        public float Time { get; private set; }

        /// <summary>When its blow lands, or its way begins (s of its own time); far away as long as nobody can know it.</summary>
        public float BlowAt { get; private set; }

        /// <summary>It strikes, or is on its way.</summary>
        public bool Strikes => Time >= StrikesFrom && Time < _ends;

        /// <summary>It has done what it came for, or was broken: it only fades, and harms nobody any more.</summary>
        public bool IsSpent => Time >= _ends;
        public bool IsOver => Time >= _ends + Goes;

        /// <summary>It has been parried, or whoever called it needs it no more.</summary>
        public bool Broken { get; private set; }

        /// <summary>How much of it is there (0 to 1).</summary>
        public float Shown => Mathf.Clamp01(Time / Comes) * Mathf.Clamp01(1f - (Time - _ends) / Goes);

        /// <summary>The way its light points (the Heron's), and how bright it is (0 to 1).</summary>
        public float BeamHeading => Heading + _sweep * BeamTurn * (Mathf.Clamp01((Time - BlowAt) / Takes) - 0.5f);
        public float BeamLight => Kind != KeeperPastKind.Heron || Time > _ends + 0.25f ? 0f : Time < BlowAt ? 0.3f * Mathf.Clamp01((Time - _stands) / 0.4f) : Mathf.Clamp01(1f - (Time - _ends) / 0.25f);

        public bool CanBeParried => IsParryable(Kind);
        public static bool IsParryable(KeeperPastKind kind) => kind == KeeperPastKind.GuardLord || kind == KeeperPastKind.Hound;

        /// <summary>So far from them it appears (m), so long it winds up (s), so fast it goes (m/s), so long its way takes at most (s), half as wide it is (m).</summary>
        public static float FarOff(KeeperPastKind kind) => kind switch
        {
            KeeperPastKind.GuardLord => 5.5f,
            KeeperPastKind.Hare => 7.5f,
            KeeperPastKind.Pangolin => 8f,
            _ => 10f,
        };

        public static float Winds(KeeperPastKind kind) => kind switch
        {
            KeeperPastKind.Hare => 1f,
            KeeperPastKind.GuardLord => 1.15f,
            KeeperPastKind.Ray => 1f,
            KeeperPastKind.Stag => 1.1f,
            KeeperPastKind.Ram => 1.1f,
            KeeperPastKind.Pangolin => 0.85f,
            _ => 1f,
        };

        public static float Speed(KeeperPastKind kind) => kind == KeeperPastKind.Ray ? 16f : kind == KeeperPastKind.Stag ? 15f : kind == KeeperPastKind.Ram ? 11.5f : kind == KeeperPastKind.Pangolin ? 9.5f : 0f;

        public static float Lasts(KeeperPastKind kind) => kind switch
        {
            KeeperPastKind.Hare => 0.6f,
            KeeperPastKind.Ray => 1.5f,
            KeeperPastKind.Stag => 1.5f,
            KeeperPastKind.Ram => 1.7f,
            KeeperPastKind.Pangolin => 2.4f,
            KeeperPastKind.Heron => 1.2f,
            _ => 0.35f,
        };

        static float Half(KeeperPastKind kind) => kind == KeeperPastKind.Ray ? 1.7f : kind == KeeperPastKind.Stag ? 1f : 1.15f;

        /// <summary>Whoever is this high is over it.</summary>
        static float Tall(KeeperPastKind kind) => kind == KeeperPastKind.Ray ? 1.6f : 2.2f;

        /// <summary>The Guard-lord's swing and the bite land at their blow; the others set out then.</summary>
        float StrikesFrom => CanBeParried ? BlowAt - 0.12f : BlowAt;

        /// <summary>Another one strikes just now: it crouches a moment longer.</summary>
        internal void Holds(float longer) => BlowAt += Time < BlowAt && BlowAt < float.MaxValue ? longer : 0f;

        /// <summary>It goes to pieces now.</summary>
        public void Break()
        {
            Broken = true;
            _ends = Mathf.Min(_ends, Time);
        }

        /// <summary>One step.</summary>
        /// <param name="hits">Gets everybody it has caught, and the way it pushes them.</param>
        /// <returns>It strikes, or sets out, in this step.</returns>
        public bool Tick(float dt, IReadOnlyList<BossTarget> players, Action<int, Vector2> hits)
        {
            float before = Time;
            Time += dt;
            if (Time >= _ends)
            {
                return false;
            }

            bool found = Find(players, out Vector2 there);
            if (!found && Time < BlowAt)
            {
                // Nobody is left for it.
                Break();
                return false;
            }

            if (Time < BlowAt)
            {
                WindUp(there, dt);
            }

            bool sets = before < BlowAt && Time >= BlowAt;
            if (sets)
            {
                _from = At;
                _ends = BlowAt + Takes;
            }

            if (Time >= BlowAt)
            {
                Strike(players, there, found, sets, dt, hits);
            }

            return sets;
        }

        /// <summary>It goes for the one it came for; if that one falls, for the nearest of the others.</summary>
        bool Find(IReadOnlyList<BossTarget> players, out Vector2 there)
        {
            float least = float.MaxValue;
            int nearest = -1;
            there = _aim;
            foreach (BossTarget player in players)
            {
                Vector2 at = Flat(player);
                float far = player.Id == TargetId ? -1f : (at - At).magnitude;
                if (player.Alive && far < least)
                {
                    (least, nearest, there) = (far, player.Id, at);
                }
            }

            TargetId = nearest >= 0 ? nearest : TargetId;
            return nearest >= 0;
        }

        void WindUp(Vector2 there, float dt)
        {
            float left = BlowAt - Time;
            Vector2 way = there - At;
            float far = way.magnitude;

            // The last of it stands fast: from there on they can get out of its way.
            if (Kind == KeeperPastKind.Heron ? Time < _stands : left > (CanBeParried ? 0.12f : 0.2f))
            {
                Heading = far > 0.05f ? Mathf.MoveTowardsAngle(Heading, HeadingOf(way), 420f * dt) : Heading;
                _aim = there;
            }

            if (Kind == KeeperPastKind.GuardLord && Time > _stands && left > 0.24f && far > 2.2f)
            {
                At += way / far * Mathf.Min(LordSpeed * dt, far - 2.2f);
            }

            if (Kind != KeeperPastKind.Hound || Time < _stands)
            {
                return;
            }

            if (BlowAt == float.MaxValue)
            {
                At += far > 0.1f ? way / far * Mathf.Min(HoundSpeed * dt, far) : Vector2.zero;
                BlowAt = far < 3f || Time > _stands + 1.6f ? Time + Crouches : BlowAt;
            }
            else if (left < 0.2f && far > 1.3f)
            {
                At += way / far * Mathf.Min(8f * dt, far - 1.3f);
            }
        }

        void Strike(IReadOnlyList<BossTarget> players, Vector2 there, bool found, bool sets, float dt, Action<int, Vector2> hits)
        {
            float gone = Time - BlowAt;
            Vector2 before = At;
            switch (Kind)
            {
                case KeeperPastKind.Hare:
                    float share = Mathf.Clamp01(gone / Takes);
                    At = Vector2.Lerp(_from, _aim, share);
                    Height = 4f * 2.9f * share * (1f - share);
                    if (gone + dt >= Takes)
                    {
                        Height = 0f;
                        At = _aim;
                        Around(players, 2f, 180f, hits);
                    }

                    return;
                case KeeperPastKind.GuardLord:
                case KeeperPastKind.Hound:
                    if (sets)
                    {
                        Around(players, Kind == KeeperPastKind.Hound ? HoundReach : LordReach, 80f, hits);
                    }

                    return;
                case KeeperPastKind.Heron:
                    foreach (BossTarget player in players)
                    {
                        Vector2 seen = Flat(player) - At, beam = Way(BeamHeading);
                        float along = Vector2.Dot(seen, beam);
                        if (player.Alive && along > 0.8f && Mathf.Abs(beam.x * seen.y - beam.y * seen.x) < 0.6f + BodyReach && _caught.Add(player.Id))
                        {
                            hits(player.Id, seen);
                        }
                    }

                    return;
            }

            float bends = Kind == KeeperPastKind.Ram ? 42f : Kind == KeeperPastKind.Pangolin ? 105f : 0f;
            if (found && bends > 0f)
            {
                Heading = Mathf.MoveTowardsAngle(Heading, HeadingOf(there - At), bends * dt);
            }

            Vector2 to = At + Way(Heading) * (Speed(Kind) * dt);
            if (to.magnitude > _radius - 0.8f && to.sqrMagnitude > At.sqrMagnitude)
            {
                if (Kind != KeeperPastKind.Pangolin)
                {
                    // Out over the edge: that was its way.
                    _ends = Kind == KeeperPastKind.Ray ? Mathf.Min(_ends, Time + 0.35f) : Time;
                }
                else
                {
                    Heading = HeadingOf(there - At);
                    to = At;
                }
            }

            At = to;
            Height = Kind == KeeperPastKind.Ray ? 0.35f : 0f;
            foreach (BossTarget player in players)
            {
                Vector2 off = Flat(player) - before, step = At - before;
                float along = step.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector2.Dot(off, step) / step.sqrMagnitude) : 0f;
                Vector2 aside = off - step * along;
                if (player.Alive && player.Position.y < Tall(Kind) && aside.magnitude < Half(Kind) + BodyReach && _caught.Add(player.Id))
                {
                    hits(player.Id, Way(Heading) + aside.normalized * 0.8f);
                }
            }
        }

        void Around(IReadOnlyList<BossTarget> players, float reach, float angle, Action<int, Vector2> hits)
        {
            foreach (BossTarget player in players)
            {
                Vector2 off = Flat(player) - At;
                if (player.Alive && player.Position.y < 2.2f && off.magnitude <= reach + BodyReach && Vector2.Angle(Way(Heading), off) <= angle && _caught.Add(player.Id))
                {
                    hits(player.Id, off.sqrMagnitude > 0.01f ? off : Way(Heading));
                }
            }
        }

        /// <summary>Seconds until its blow reaches somebody there and can be parried, or -1.</summary>
        public float TimeToBlow(Vector2 place)
        {
            float left = BlowAt - Time;
            if (!CanBeParried || Broken || left <= 0f || left > 1.5f)
            {
                return -1f;
            }

            Vector2 off = place - At;
            float comes = Kind == KeeperPastKind.GuardLord ? LordSpeed * Mathf.Max(0f, left - 0.24f) : Mathf.Min(1.7f, 8f * Mathf.Min(left, 0.2f)), reach = (Kind == KeeperPastKind.Hound ? HoundReach : LordReach) + BodyReach;
            bool ahead = Vector2.Angle(Way(Heading), off) <= 80f || off.magnitude < 0.3f;
            return off.magnitude - comes <= reach && ahead ? left : -1f;
        }

        static Vector2 Flat(in BossTarget player) => new Vector2(player.Position.x, player.Position.z);
        static Vector2 Way(float heading) => new Vector2(Mathf.Sin(heading * Mathf.Deg2Rad), Mathf.Cos(heading * Mathf.Deg2Rad));
        static float HeadingOf(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
    }
}
