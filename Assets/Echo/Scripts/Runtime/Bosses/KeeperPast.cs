using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>Bosses they have beaten on the way, in the order they met them. Each does one move of its own fight, as it was there.</summary>
    public enum KeeperPastKind
    {
        /// <summary>Leaps on where whoever it looks at is going.</summary>
        Hare,

        /// <summary>One round swing of his hook, at the height of a shin. Can be parried, and jumped.</summary>
        GuardLord,

        /// <summary>Skips over the floor like a flat stone, in a straight line.</summary>
        Ray,

        /// <summary>Scrapes, lowers its head and charges a straight line.</summary>
        Stag,

        /// <summary>Winds itself up and charges a straight line.</summary>
        Ram,

        /// <summary>Curls up and rolls; at the edge it turns round to them once more.</summary>
        Pangolin,

        /// <summary>Stands off on its long legs and brings its bill down on one spot. Can be parried.</summary>
        Heron,

        /// <summary>Runs up and bites. Can be parried.</summary>
        Hound,
    }

    /// <summary>
    /// An echo of a boss they have beaten, engine-free: it comes out of the air, does one thing of its own, and is gone. It has no health and
    /// nobody can strike it. A hook, a bill and teeth can be parried, and that breaks it; a whole body that comes at them can't.
    /// </summary>
    public sealed class KeeperPast
    {
        /// <summary>It takes shape in so long, and is gone so long after its blow (s).</summary>
        public const float Comes = 0.5f, Goes = 0.55f;

        /// <summary>One that follows on another is there sooner, and winds up as it comes (s).</summary>
        const float ComesAfter = 0.3f;

        /// <summary>The Pangolin's ball and the others' bodies are drawn at so much of their size: the great echo fights here as well.</summary>
        public const float BallSize = 0.68f;

        /// <summary>So much floor (m) it gives up to come from where they see it; and one that follows, to stand where they are going.</summary>
        const float Unseen = 9f, Ahead = 3f;

        /// <summary>Several of them stand at least so far from each other (m).</summary>
        const float Apart = 4.5f;

        const float BodyReach = 0.25f, FastestLead = 8f;

        /// <summary>One that follows finds its place round the spot where they will be so much later: it winds up while they run (s).</summary>
        const float Meanwhile = 0.7f;

        // The Guard-lord walks up to them, and stands so long before her hook is there (s); her swing takes a third of a turn to either side.
        const float LordReach = 2.95f, LordSpeed = 4.4f, LordStops = 2.2f, LordSwings = 0.24f, LordAngle = 80f, LordLow = 0.55f;

        // The hound never stops: its jaws begin to close while it still runs, and it is beside them as they do.
        const float HoundReach = 2.1f, HoundSpeed = 12f, HoundBites = 15f, HoundAngle = 45f, TeethClose = 16 / 30f, RunsAtMost = 1.6f;

        // The Heron's bill is so long, and hits so far round its spot; that spot goes after them slower than they run.
        const float BillReach = 6.39f, BillWide = 0.8f, BillFollows = 4.6f;

        const float HareHigh = 3.2f, HareWide = 2.35f;

        /// <summary>The Ray touches the floor so often on its way (m), and rises so high in between (m).</summary>
        public const float Skips = 4.5f, SkipHigh = 0.6f;

        /// <summary>The Stag and the Ram slide to a stand in so long, and harm nobody any more (s).</summary>
        const float Brakes = 0.36f;

        /// <summary>The Pangolin digs in at the edge for so long before it rolls on (s).</summary>
        const float Digs = 0.26f;

        readonly HashSet<int> _caught = new HashSet<int>();
        readonly float _radius, _stands, _shapes, _leads;
        Vector2 _from;
        Vector2 _aim;
        Vector2 _going;
        Vector2? _seen;
        float _away;
        float _digs;
        float _ends = float.MaxValue;

        /// <param name="turn">Which side it comes from (0 to 1): the first one from there with enough floor, and one they can see: the camera looks north, so behind them is the edge of the picture.</param>
        /// <param name="strikes">So much of its damage it does (share).</param>
        /// <param name="others">They are there already: it comes from somewhere else.</param>
        /// <param name="follows">It comes while they get out of another one's way: it winds up as it appears, on the side they are going to.</param>
        /// <param name="going">So they move now (m/s).</param>
        /// <param name="leads">It aims at where they will be so much later, on top of what it always does (s).</param>
        public KeeperPast(int number, KeeperPastKind kind, int target, Vector2 at, float turn, float radius, float strikes = 1f, IReadOnlyList<KeeperPast> others = null, bool follows = false, Vector2 going = default, float leads = 0f)
        {
            Damage = strikes;
            Takes = Lasts(kind);
            _shapes = follows ? ComesAfter : Comes;
            _stands = follows ? 0f : Comes;
            _going = Vector2.ClampMagnitude(going, FastestLead);
            _leads = leads;
            Number = number;
            Kind = kind;
            TargetId = target;
            _radius = radius;
            float far = FarOff(kind), most = float.MinValue;
            Vector2 about = follows ? Vector2.ClampMagnitude(at + _going * Meanwhile, radius - 0.5f) : at;
            for (int i = 0; i < 16; i++)
            {
                Vector2 way = Way(turn * 360f + i * 22.5f), place = Vector2.ClampMagnitude(about + way * far, radius - 1.2f);
                Vector2 off = place - about;
                float worth = Mathf.Min(off.magnitude, far) - 0.03f * i - Unseen * Mathf.Max(0f, -off.y / Mathf.Max(1f, off.magnitude) - 0.1f);
                worth += follows ? Ahead * Vector2.Dot(way, _going) / FastestLead : 0f;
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
            _away = (at - At).magnitude;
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
        public float Takes { get; private set; }

        /// <summary>So long after it has met them it says goodbye, although its way isn't over (s): another one comes.</summary>
        public float Stays { get; set; } = float.MaxValue;

        /// <summary>How high it is off the floor (m).</summary>
        public float Height { get; private set; }
        public float Time { get; private set; }

        /// <summary>When its blow lands, or its way begins (s of its own time); far away as long as nobody can know it.</summary>
        public float BlowAt { get; private set; }

        /// <summary>When it is where they are (s of its own time): a blow at once, a leap as it lands, a run once it has come so far.</summary>
        public float MeetsAt => BlowAt >= float.MaxValue ? float.MaxValue : BlowAt + (CanBeParried ? 0f : Kind == KeeperPastKind.Hare ? Takes : _away / Speed(Kind));

        /// <summary>It strikes, or is on its way.</summary>
        public bool Strikes => Time >= StrikesFrom && Time < _ends;

        /// <summary>It has done what it came for, or was broken: it only fades, and harms nobody any more.</summary>
        public bool IsSpent => Time >= _ends;
        public bool IsOver => Time >= _ends + Goes;

        /// <summary>So long it has been fading (s).</summary>
        public float Fades => Mathf.Max(0f, Time - _ends);

        /// <summary>It has been parried, or whoever called it needs it no more.</summary>
        public bool Broken { get; private set; }

        /// <summary>How much of it is there (0 to 1).</summary>
        public float Shown => Mathf.Clamp01(Time / _shapes) * Mathf.Clamp01(1f - (Time - _ends) / Goes);

        public bool CanBeParried => IsParryable(Kind);
        public static bool IsParryable(KeeperPastKind kind) => kind == KeeperPastKind.GuardLord || kind == KeeperPastKind.Heron || kind == KeeperPastKind.Hound;

        /// <summary>So far from them it appears (m), so long it winds up (s), so fast it goes (m/s), so long its way takes at most (s), half as wide it is (m).</summary>
        public static float FarOff(KeeperPastKind kind) => kind switch
        {
            KeeperPastKind.GuardLord => 5.5f,
            KeeperPastKind.Heron => 7f,
            KeeperPastKind.Hare => 7.5f,
            _ => 10f,
        };

        public static float Winds(KeeperPastKind kind) => kind switch
        {
            KeeperPastKind.Hare => 0.9f,
            KeeperPastKind.GuardLord => 1.15f,
            KeeperPastKind.Stag => 1.2f,
            KeeperPastKind.Ram => 1.2f,
            KeeperPastKind.Pangolin => 0.96f,
            KeeperPastKind.Heron => 1.05f,
            _ => 1f,
        };

        public static float Speed(KeeperPastKind kind) => kind == KeeperPastKind.Ray ? 16f : kind == KeeperPastKind.Stag ? 19f : kind == KeeperPastKind.Ram ? 17f : kind == KeeperPastKind.Pangolin ? 12.6f : 0f;

        public static float Lasts(KeeperPastKind kind) => kind switch
        {
            KeeperPastKind.Hare => 0.75f,
            KeeperPastKind.Ray => 1.5f,
            KeeperPastKind.Stag => 1.5f,
            KeeperPastKind.Ram => 1.7f,
            KeeperPastKind.Pangolin => 2.4f,
            KeeperPastKind.Heron => 0.45f,
            _ => 0.35f,
        };

        static float Half(KeeperPastKind kind) => kind == KeeperPastKind.Ray ? 0.9f : kind == KeeperPastKind.Pangolin ? 1.15f : 0.77f;

        /// <summary>Whoever is this high above it is over it.</summary>
        static float Tall(KeeperPastKind kind) => kind == KeeperPastKind.Ray ? 0.9f : 2.2f;

        /// <summary>So long before its blow it stands fast (s): from there on they can get out of its way.</summary>
        static float Locks(KeeperPastKind kind) => kind switch
        {
            KeeperPastKind.Hare => 0.1f,
            KeeperPastKind.Stag => 0.4f,
            KeeperPastKind.Ram => 0.3f,
            KeeperPastKind.Pangolin => 0.26f,
            KeeperPastKind.Heron => 0.32f,
            KeeperPastKind.Ray => 0.25f,
            _ => 0.12f,
        };

        /// <summary>It aims at where they will be so much later (s), as it does in its own fight.</summary>
        static float Leads(KeeperPastKind kind) => kind switch
        {
            KeeperPastKind.Hare => 0.7f,
            KeeperPastKind.Stag => 0.18f,
            KeeperPastKind.Ram => 0.16f,
            KeeperPastKind.Pangolin => 0.16f,
            // Else its bill comes down behind everybody who only walks on.
            KeeperPastKind.Heron => 0.16f,
            _ => 0f,
        };

        /// <summary>It begins to brake so far past them (m).</summary>
        static float Beyond(KeeperPastKind kind) => kind == KeeperPastKind.Stag ? 5f : kind == KeeperPastKind.Ram ? 4.6f : float.MaxValue;

        /// <summary>A hook, a bill and teeth land at their blow; the others set out then.</summary>
        float StrikesFrom => CanBeParried ? BlowAt - 0.12f : BlowAt;

        /// <summary>Another one strikes just now: it waits a moment longer.</summary>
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
                if (!Broken && Beyond(Kind) < float.MaxValue && Fades < Brakes)
                {
                    At = Vector2.ClampMagnitude(At + Way(Heading) * (Speed(Kind) * (1f - Fades / Brakes) * dt), _radius - 0.5f);
                }

                return false;
            }

            bool found = Find(players, dt, out Vector2 there);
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
                if (Speed(Kind) > 0f)
                {
                    _away = Mathf.Max(0f, Vector2.Dot(there - At, Way(Heading)));
                    Takes = Mathf.Min(Takes, (_away + Beyond(Kind)) / Speed(Kind));
                }

                _ends = Mathf.Min(BlowAt + Takes, MeetsAt + Stays);
            }

            if (Time >= BlowAt)
            {
                Strike(players, there, found, sets, dt, hits);
            }

            return sets;
        }

        /// <summary>It goes for the one it came for; if that one falls, for the nearest of the others.</summary>
        bool Find(IReadOnlyList<BossTarget> players, float dt, out Vector2 there)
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

            if (nearest < 0)
            {
                return false;
            }

            if (_seen.HasValue && nearest == TargetId && dt > 0f)
            {
                _going = Vector2.Lerp(_going, Vector2.ClampMagnitude((there - _seen.Value) / dt, FastestLead), 1f - Mathf.Exp(-10f * dt));
            }

            _seen = there;
            TargetId = nearest;
            return true;
        }

        void WindUp(Vector2 there, float dt)
        {
            float left = BlowAt - Time;
            Vector2 goal = Vector2.ClampMagnitude(there + _going * (Leads(Kind) + _leads), _radius - 0.5f);
            bool free = left > Locks(Kind);
            if (Kind == KeeperPastKind.Heron)
            {
                Reach(goal, free, left, dt);
                return;
            }

            if (free)
            {
                _aim = goal;
                Heading = (_aim - At).sqrMagnitude > 0.0025f ? Mathf.MoveTowardsAngle(Heading, HeadingOf(_aim - At), 420f * dt) : Heading;
                _away = Speed(Kind) > 0f ? (_aim - At).magnitude : _away;
            }

            Vector2 way = goal - At;
            float far = way.magnitude;
            if (Kind == KeeperPastKind.GuardLord && Time > _stands && left > LordSwings && far > LordStops)
            {
                At += way / far * Mathf.Min(LordSpeed * dt, far - LordStops);
            }

            if (Kind != KeeperPastKind.Hound || Time < _stands)
            {
                return;
            }

            if (BlowAt >= float.MaxValue)
            {
                At += Way(Heading) * Mathf.Min(HoundSpeed * dt, Mathf.Max(0f, far - 1f));
                BlowAt = far < HoundSpeed * TeethClose || Time > _stands + RunsAtMost ? Time + TeethClose : BlowAt;
            }
            else
            {
                // As fast as it takes for its teeth to be beside them when they close.
                At += Way(Heading) * (Mathf.Clamp(Mathf.Max(0f, far - 1f) / Mathf.Max(dt, left), 0f, HoundBites) * dt);
            }

            _away = Mathf.Max(0f, (there - At).magnitude - 1f);
        }

        /// <summary>The Heron's spot goes after them, slower than they run, and stands; it hops to where its bill reaches it, and draws back.</summary>
        void Reach(Vector2 goal, bool free, float left, float dt)
        {
            if (free)
            {
                _aim = Vector2.MoveTowards(_aim, goal, BillFollows * dt);
            }

            Vector2 way = _aim - At;
            float liked = way.sqrMagnitude > 0.04f ? HeadingOf(way) : Heading, heading = liked;
            for (int i = 0; i < 24; i++)
            {
                heading = liked + 15f * ((i + 1) / 2) * (i % 2 == 0 ? 1 : -1);
                if ((_aim - Way(heading) * BillReach).magnitude < _radius - 1f)
                {
                    break;
                }
            }

            float rest = Mathf.Max(dt, left - 0.1f);
            At += (_aim - Way(heading) * BillReach - At) * Mathf.Clamp01(1.7f * dt / rest);
            way = _aim - At;
            Heading = way.sqrMagnitude > 0.04f ? Mathf.LerpAngle(Heading, HeadingOf(way), left <= 0.1f ? 1f : Mathf.Clamp01(2.4f * dt / rest)) : Heading;
        }

        void Strike(IReadOnlyList<BossTarget> players, Vector2 there, bool found, bool sets, float dt, Action<int, Vector2> hits)
        {
            float gone = Time - BlowAt;
            switch (Kind)
            {
                case KeeperPastKind.Hare:
                    float share = Mathf.Clamp01(gone / Takes);
                    At = Vector2.Lerp(_from, _aim, share);
                    Height = 4f * HareHigh * share * (1f - share);
                    if (gone + dt >= Takes)
                    {
                        Height = 0f;
                        At = _aim;
                        Around(players, At, HareWide, 180f, 2.2f, hits);
                    }

                    return;
                case KeeperPastKind.GuardLord:
                    if (sets)
                    {
                        Around(players, At, LordReach, LordAngle, LordLow, hits);
                    }

                    return;
                case KeeperPastKind.Hound:
                    if (sets)
                    {
                        Around(players, At, HoundReach, HoundAngle, 2.2f, hits);
                    }

                    return;
                case KeeperPastKind.Heron:
                    if (sets)
                    {
                        At = _aim - Way(Heading) * BillReach;
                        Around(players, _aim, BillWide, 180f, 3f, hits);
                    }

                    return;
            }

            Run(players, there, found, dt, hits);
        }

        void Run(IReadOnlyList<BossTarget> players, Vector2 there, bool found, float dt, Action<int, Vector2> hits)
        {
            Vector2 before = At;
            if (_digs > 0f)
            {
                _digs -= dt;
                Heading = _digs > 0f ? Heading : HeadingOf(there + _going * Leads(Kind) - At);
                return;
            }

            if (Kind == KeeperPastKind.Pangolin && found && Vector2.Dot(there - At, Way(Heading)) > 3f)
            {
                Heading = Mathf.MoveTowardsAngle(Heading, HeadingOf(there - At), 16f * dt);
            }

            Vector2 to = At + Way(Heading) * (Speed(Kind) * dt);
            if (to.magnitude > _radius - 0.8f && to.sqrMagnitude > At.sqrMagnitude)
            {
                if (Kind == KeeperPastKind.Pangolin)
                {
                    _digs = Digs;
                    return;
                }

                // Out over the edge: that was its way.
                _ends = Kind == KeeperPastKind.Ray ? Mathf.Min(_ends, Time + 0.35f) : Time;
            }

            At = to;
            Height = Kind == KeeperPastKind.Ray ? SkipHigh * Mathf.Abs(Mathf.Sin(Mathf.PI * (At - _from).magnitude / Skips)) : 0f;
            foreach (BossTarget player in players)
            {
                Vector2 off = Flat(player) - before, step = At - before;
                float along = step.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector2.Dot(off, step) / step.sqrMagnitude) : 0f;
                Vector2 aside = off - step * along;
                if (player.Alive && player.Position.y < Height + Tall(Kind) && aside.magnitude < Half(Kind) + BodyReach && _caught.Add(player.Id))
                {
                    hits(player.Id, Way(Heading) + aside.normalized * 0.8f);
                }
            }
        }

        /// <summary>Everybody about a place, within that angle of the way it looks and lower than that.</summary>
        void Around(IReadOnlyList<BossTarget> players, Vector2 place, float reach, float angle, float under, Action<int, Vector2> hits)
        {
            foreach (BossTarget player in players)
            {
                Vector2 off = Flat(player) - place;
                bool before = off.magnitude < 0.3f || Vector2.Angle(Way(Heading), off) <= angle;
                if (player.Alive && player.Position.y < under && off.magnitude <= reach + BodyReach && before && _caught.Add(player.Id))
                {
                    hits(player.Id, off.sqrMagnitude > 0.01f ? off : Way(Heading));
                }
            }
        }

        /// <summary>Seconds until its blow reaches somebody there and can be parried, or -1.</summary>
        /// <param name="id">Who stands there, if that is known: it has seen how the one it is after moves.</param>
        public float TimeToBlow(Vector2 place, int id = -1)
        {
            float left = BlowAt - Time;
            if (!CanBeParried || Broken || left <= 0f || left > 1.5f)
            {
                return -1f;
            }

            if (Kind == KeeperPastKind.Heron)
            {
                return (place - _aim).magnitude <= BillWide + BodyReach + BillFollows * Mathf.Max(0f, left - Locks(Kind)) ? left : -1f;
            }

            // What counts is where it stands by then, seen from there: it comes up to whoever it is after, and somebody else may be beside it or behind.
            bool hound = Kind == KeeperPastKind.Hound;
            Vector2 ahead = _aim - At, way = hound || ahead.sqrMagnitude < 0.01f ? Way(Heading) : ahead.normalized;
            Vector2 from = At + way * (hound ? Mathf.Min(HoundBites * left, _away) : Mathf.Clamp(ahead.magnitude - LordStops, 0f, LordSpeed * Mathf.Max(0f, left - LordSwings)));
            Vector2 off = place + (!hound && id == TargetId ? _going * left : Vector2.zero) - from;
            bool before = off.magnitude < 0.3f || Vector2.Angle(Way(Heading), off) <= (hound ? HoundAngle : LordAngle);
            return off.magnitude <= (hound ? HoundReach : LordReach) + BodyReach && before ? left : -1f;
        }

        /// <summary>The same for one that no blade holds: seconds until its body is there, or -1. Whoever has left its way is told nothing.</summary>
        public float TimeToMeet(int id, Vector2 place)
        {
            float left = BlowAt - Time;
            if (CanBeParried || IsSpent || left > 1.5f || _caught.Contains(id))
            {
                return -1f;
            }

            // As long as it still turns after them, whoever it is after can't be sure of having left its way; and it may only cross theirs later.
            bool after = id == TargetId;
            float turns = after && left > Locks(Kind) ? 3f : 0.15f;
            if (Kind == KeeperPastKind.Hare)
            {
                float lands = left + Takes;
                return lands > 0f && Mathf.Min((place - _aim).magnitude, after ? (place + _going * lands - _aim).magnitude : float.MaxValue) <= HareWide + BodyReach + turns ? lands : -1f;
            }

            Vector2 off = place - At, way = Way(Heading);
            float along = Vector2.Dot(off, way), wide = Half(Kind) + BodyReach;
            float meets = Mathf.Max(0f, left) + _digs + Mathf.Max(0f, along - wide) / Speed(Kind);
            float aside = Aside(off, way), later = after ? Aside(off + _going * meets, way) : aside;
            return along > 0f && Mathf.Min(aside, later) <= wide + turns && Time + meets < _ends ? Mathf.Max(0.01f, meets) : -1f;
        }

        static float Aside(Vector2 off, Vector2 way) => Mathf.Abs(off.x * way.y - off.y * way.x);

        static Vector2 Flat(in BossTarget player) => new Vector2(player.Position.x, player.Position.z);
        static Vector2 Way(float heading) => new Vector2(Mathf.Sin(heading * Mathf.Deg2Rad), Mathf.Cos(heading * Mathf.Deg2Rad));
        static float HeadingOf(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
    }
}
