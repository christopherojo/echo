using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>How each of the Mill Hare's moves goes, once it has chosen it.</summary>
    public sealed partial class MillHareBrain
    {
        // Moments in its takes (Art/Blender/Claude/MillHare/clips.py, 30 frames a second).
        const float Frame = 1f / 30f;
        public const float ThumpTime = 40 * Frame, KickAt = 30 * Frame, KickFlop = 41 * Frame, KickUp = 84 * Frame, KickTime = 96 * Frame;
        public const float BoxTime = 54 * Frame, BoxLongTime = 78 * Frame, SlamAt = 48 * Frame, SlamUp = 66 * Frame;
        public const float HaymakerAt = 42 * Frame, HaymakerStuck = 45 * Frame, HaymakerUp = 64 * Frame, HaymakerTime = 80 * Frame;
        public const float SweepStart = 13 * Frame, SweepEnd = 23 * Frame, SweepTime = 34 * Frame;
        public const float StonesAt = 25 * Frame, StonesTime = 44 * Frame;
        public const float ShedBurst = 27 * Frame, ShedTime = 54 * Frame;

        /// <summary>
        /// While its row goes on it doesn't stay for the rest of a take: from here it turns to its next target. The kick is out and it
        /// hasn't come down on its belly yet, a fist is back or on the ground, the legs are under it again.
        /// </summary>
        public const float KickOn = 35 * Frame, BoxOn = 34 * Frame, BoxLongOn = 53 * Frame, HaymakerOn = 48 * Frame, SweepOn = 29 * Frame, StonesOn = 32 * Frame;

        /// <summary>When its hind foot strikes the ground, before the fight and after it has shed its armour.</summary>
        public static readonly float[] ThumpDrums = { 11 * Frame, 19 * Frame, 27 * Frame };
        static readonly float[] ShedDrums = { 42 * Frame, 49 * Frame };
        static readonly float[] Jabs = { 16 * Frame, 26 * Frame }, JabsBare = { 14 * Frame, 22 * Frame, 30 * Frame };

        const float ReelFall = 0.4f, SweepLegs = 25f, StoneHeight = 0.6f, PlayerWidth = 0.35f;

        /// <summary>Seconds until its next blow that can be parried lands on whoever it is meant for; 0 for none.</summary>
        public float NextBlow { get; private set; }

        /// <summary>Seconds until its whole weight comes down on somebody or through them: no blade stops that. 0 for nothing of the kind.</summary>
        public float NextHeavy { get; private set; }

        /// <summary>Which punch comes next, from 0.</summary>
        public int NextJab { get; private set; }

        float[] Punches => IsBare ? JabsBare : Jabs;

        /// <summary>Works out <see cref="NextBlow"/> and <see cref="NextHeavy"/>; the owner asks once a frame, after the tick.</summary>
        public void ReckonBlow(IReadOnlyList<BossTarget> players)
        {
            float at = 0f;
            NextBlow = 0f;
            NextHeavy = HeavyIn(players);
            switch (Phase)
            {
                case HarePhase.BackKick:
                    at = KickAt;
                    break;
                case HarePhase.Haymaker:
                    at = HaymakerAt;
                    break;
                case HarePhase.Sweep:
                    at = SweepStart;
                    break;
                case HarePhase.Box:
                    NextJab = 0;
                    foreach (float jab in Punches)
                    {
                        if (jab > PhaseTime)
                        {
                            at = jab;
                            break;
                        }

                        NextJab++;
                    }

                    break;
            }

            NextBlow = Mathf.Max(0f, at - PhaseTime) / Pace;
        }

        float HeavyIn(IReadOnlyList<BossTarget> players)
        {
            float left = Mathf.Max(0f, PhaseLength - PhaseTime);
            switch (Phase)
            {
                case HarePhase.Tell when Leaping != HareLeap.Rim:
                    return left + FlightOfLeap;
                case HarePhase.Leap when Leaping != HareLeap.Rim:
                    return left;
                case HarePhase.Box when IsBare && PhaseTime >= Punches[Punches.Length - 1]:
                    return Mathf.Max(0f, SlamAt - PhaseTime) / Pace;
                case HarePhase.Shed:
                    return Mathf.Max(0f, ShedBurst - PhaseTime);
                case HarePhase.Perch:
                case HarePhase.Dive:
                    if (!Find(players, TargetId, out BossTarget target) || _struck.Contains(TargetId))
                    {
                        return 0f;
                    }

                    float flight = Vector3.Dot(Flat(target.Position) - Position, Facing) - 1.5f;
                    return flight > 0f ? flight / _config.DiveSpeed + (Phase == HarePhase.Perch ? left : 0f) : 0f;
                default:
                    return 0f;
            }
        }

        /// <summary>How long the wind-up it is in takes (s), 0 outside of one. Its fists follow each other faster than that, and keep their time.</summary>
        public float Tell
        {
            get
            {
                switch (Phase)
                {
                    case HarePhase.Tell:
                    case HarePhase.Perch:
                        return PhaseLength;
                    case HarePhase.BackKick:
                        return PhaseTime < KickAt ? KickAt / Pace : 0f;
                    case HarePhase.Box:
                        return PhaseTime < SlamAt ? Punches[0] / Pace : 0f;
                    case HarePhase.Sweep:
                        return PhaseTime < SweepStart ? SweepStart / Pace : 0f;
                    default:
                        return 0f;
                }
            }
        }

        void Drum(float before, float[] moments)
        {
            foreach (float moment in moments)
            {
                if (Passes(before, moment))
                {
                    _events.Add(new HareEvent(HareEventKind.Drum, Position - Facing));
                }
            }
        }

        // ---- Leaps --------------------------------------------------------------------------------------------------------

        float HeightOfLeap => Leaping == HareLeap.Big ? _config.LeapHeight : Leaping == HareLeap.Vault ? _config.VaultHeight : _config.SmallHeight;
        float FlightOfLeap => Leaping == HareLeap.Big || Leaping == HareLeap.Rim ? _config.LeapDuration : _config.SmallLeap;

        /// <summary>Carries it from where it left to where it lands.</summary>
        void Fly(float height)
        {
            float t = Share;
            Position = Vector3.Lerp(_from, _to, t);
            Height = Mathf.Lerp(_fromHeight, _toHeight, t) + 4f * height * t * (1f - t);
        }

        void Leave(Vector3 to, float toHeight)
        {
            _from = Position;
            _fromHeight = Height;
            _to = LandsAt = to;
            _toHeight = toHeight;
        }

        /// <summary>To another spot at its liking's distance from its target, round to one side.</summary>
        void Hop(IReadOnlyList<BossTarget> players)
        {
            if (!Find(players, TargetId, out BossTarget target))
            {
                return;
            }

            Vector3 at = Flat(target.Position);
            Vector3 from = Position - at;
            from = from.sqrMagnitude > 0.01f ? from.normalized : -Facing;
            float side = _random.Next(2) == 0 ? -1f : 1f;
            Vector3 best = Position;
            for (int i = 0; i < 2; i++, side = -side)
            {
                Vector3 want = at + Quaternion.AngleAxis(side * (30f + 30f * (float)_random.NextDouble()), Vector3.up) * from * _config.KeepDistance;
                Vector3 to = ClampToCourt(Position + Vector3.ClampMagnitude(want - Position, _config.HopLength));
                if ((to - Position).sqrMagnitude > (best - Position).sqrMagnitude)
                {
                    best = to;
                }

                if ((best - Position).magnitude > 1.5f)
                {
                    break;
                }
            }

            Hops++;
            Leave(best, 0f);
            Enter(HarePhase.Hop, _config.HopTime);
        }

        void Crouch(HareLeap leap, float time, IReadOnlyList<BossTarget> players)
        {
            Leaping = leap;
            if (leap == HareLeap.Rim)
            {
                LandsAt = RimSpot(players);
                Face(LandsAt - Position);
                TargetLocked = true;
            }

            Enter(HarePhase.Tell, time);
        }

        /// <summary>It turns with whoever it means, and goes for where they will be when it comes down.</summary>
        void TickTell(IReadOnlyList<BossTarget> players)
        {
            if (!TargetLocked)
            {
                if (!Find(players, TargetId, out BossTarget target))
                {
                    if (!PickTarget(players))
                    {
                        _chain.Clear();
                        GoIdle();
                    }

                    return;
                }

                Vector3 ahead = Watch.Ahead(target, Mathf.Max(0f, PhaseLength - PhaseTime) + FlightOfLeap, _config.Lead);
                if (Leaping == HareLeap.Vault)
                {
                    Vector3 way = ahead - Position;
                    ahead += (way.sqrMagnitude > 0.01f ? way.normalized : Facing) * _config.VaultPast;
                }

                LandsAt = ClampToCourt(ahead);
                Face(LandsAt - Position);
                TargetLocked = Leaping == HareLeap.Big && PhaseTime >= _config.LockTime;
            }

            if (!Over)
            {
                return;
            }

            TargetLocked = true;
            if (Leaping == HareLeap.Vault)
            {
                Vaults++;
            }
            else
            {
                Leaps++;
            }

            Leave(LandsAt, Leaping == HareLeap.Rim ? _config.RimHeight : 0f);
            Enter(HarePhase.Leap, FlightOfLeap);
        }

        void Touchdown(IReadOnlyList<BossTarget> players)
        {
            Position = _to;
            Height = _toHeight;
            TargetLocked = false;
            if (Leaping == HareLeap.Rim)
            {
                _perchHurt = 0f;
                LookAtTarget(players);
                Enter(HarePhase.Perch, _config.PerchTime);
                return;
            }

            bool big = Leaping == HareLeap.Big;
            _events.Add(new HareEvent(HareEventKind.Landing, Position, Within(players, Position, big ? _config.LandingRadius : _config.SmallRadius)));
            if (big && _chain.Count > 0 && Behind(players, 1.2f).Count == 0)
            {
                // It meant to kick, but there is nobody behind it: it is as winded as after any great leap.
                _chain.Clear();
            }

            float winded = IsBare ? _config.RecoverBare : _config.RecoverDuration;
            Enter(HarePhase.Recover, big && _chain.Count == 0 && !Chain.GoesOn ? winded : _config.SmallRecover);
        }

        // ---- Kicks and punches --------------------------------------------------------------------------------------------

        void TickBox(float dt, float before, IReadOnlyList<BossTarget> players)
        {
            float[] punches = Punches;
            bool found = Find(players, TargetId, out BossTarget target);
            if (PhaseTime < punches[punches.Length - 1] && found)
            {
                Vector3 to = Flat(target.Position) - Position;
                if (to.sqrMagnitude > 0.01f)
                {
                    Facing = Vector3.RotateTowards(Facing, to.normalized, _config.BoxTurn * Mathf.Deg2Rad * dt, 0f);
                }
            }

            foreach (float punch in punches)
            {
                // It steps into every punch.
                const float Stride = 5 * Frame;
                if (PhaseTime > punch - Stride && PhaseTime <= punch && (!found || (Flat(target.Position) - Position).magnitude > 2.1f))
                {
                    Position = ClampToCourt(Position + Facing * (_config.BoxStep * dt / Stride));
                }

                if (Passes(before, punch))
                {
                    _events.Add(new HareEvent(HareEventKind.Jab, Position, InCone(players, Facing, _config.BoxRange, _config.BoxHalfAngle)));
                }
            }

            if (IsBare && Passes(before, SlamAt))
            {
                Vector3 centre = Position + Facing * _config.SlamAhead;
                _events.Add(new HareEvent(HareEventKind.Slam, centre, Within(players, centre, _config.SlamRadius)));
            }

            NextIfOver(players);
        }

        /// <summary>A light spring to right before its target.</summary>
        void ComeNear(IReadOnlyList<BossTarget> players)
        {
            if (!Find(players, TargetId, out BossTarget target))
            {
                _chain.Clear();
                GoIdle();
                return;
            }

            Vector3 way = Flat(target.Position) - Position;
            Face(way);
            float far = way.magnitude - _config.HaymakerNear;
            if (far <= 0.4f)
            {
                Next(players);
                return;
            }

            Hops++;
            Leave(ClampToCourt(Position + Facing * far), 0f);
            Enter(HarePhase.Hop, Mathf.Max(_config.HopTime, far / _config.HaymakerRush));
        }

        /// <summary>It rears up and draws one fist far back, turns with its target nearly to the end, and falls into a single long punch.</summary>
        void TickHaymaker(float dt, float before, IReadOnlyList<BossTarget> players)
        {
            // It has made up its mind this long before the blow; the lunge into it takes the last frames.
            const float Settled = 0.2f, Stride = 5 * Frame;
            bool found = Find(players, TargetId, out BossTarget target);
            if (!found && PhaseTime < HaymakerAt - Settled)
            {
                found = PickTarget(players) && Find(players, TargetId, out target);
            }

            Vector3 to = found ? Flat(target.Position) - Position : Vector3.zero;
            if (PhaseTime < HaymakerAt - Settled && to.sqrMagnitude > 0.01f)
            {
                Facing = Vector3.RotateTowards(Facing, to.normalized, _config.HaymakerTurn * Mathf.Deg2Rad * dt, 0f);
            }

            if (PhaseTime > HaymakerAt - Stride && PhaseTime <= HaymakerAt && (!found || to.magnitude > 2.1f))
            {
                Position = ClampToCourt(Position + Facing * (_config.HaymakerStep * dt / Stride));
            }

            if (Passes(before, HaymakerAt))
            {
                _events.Add(new HareEvent(HareEventKind.Haymaker, Position, InCone(players, Facing, _config.HaymakerRange, _config.HaymakerHalfAngle)));
            }

            NextIfOver(players);
        }

        void TickSweep(IReadOnlyList<BossTarget> players)
        {
            float turned = Mathf.Abs(Spin);
            Spin = 360f * Mathf.Clamp01((PhaseTime - SweepStart) / (SweepEnd - SweepStart)) * _sweepWay;
            if (PhaseTime >= SweepStart && turned < 360f)
            {
                List<int> hits = null;
                foreach (BossTarget player in players)
                {
                    Vector3 offset = Flat(player.Position) - Position;
                    if (!player.Alive || _struck.Contains(player.Id) || offset.magnitude > _config.SweepRange || player.Position.y - _floor > _config.SweepClears)
                    {
                        continue;
                    }

                    // How far round from where its legs began, the way they turn.
                    float at = Mathf.Repeat(Vector3.SignedAngle(-Facing, offset, Vector3.up) * _sweepWay, 360f);
                    if (at > turned - SweepLegs && at < Mathf.Abs(Spin) + SweepLegs || at - 360f > turned - SweepLegs)
                    {
                        _struck.Add(player.Id);
                        (hits = hits ?? new List<int>()).Add(player.Id);
                    }
                }

                if (hits != null || turned <= 0f)
                {
                    _events.Add(new HareEvent(HareEventKind.Sweep, Position, hits));
                }
            }

            if (IsDizzy)
            {
                PhaseLength = SweepTime + _config.SweepDizzy;
            }

            if (Over)
            {
                Spin = 0f;
                _sweepWay = _random.Next(2) == 0 ? -1 : 1;
                Next(players);
            }
        }

        // ---- Paving stones ------------------------------------------------------------------------------------------------

        void TickThrow(float dt, float before, IReadOnlyList<BossTarget> players)
        {
            if (PhaseTime < StonesAt - 4 * Frame && Find(players, TargetId, out BossTarget target))
            {
                // Its rump comes round to them while it digs.
                Vector3 to = Flat(target.Position) - Position;
                Vector3 aim = Watch.Ahead(target, StonesAt - PhaseTime + to.magnitude / _config.StoneSpeed, 0.7f) - Position;
                if (aim.sqrMagnitude > 0.01f)
                {
                    Facing = Flat(Quaternion.RotateTowards(Quaternion.LookRotation(Facing), Quaternion.LookRotation(-aim.normalized), 420f * dt) * Vector3.forward).normalized;
                }
            }

            if (Passes(before, StonesAt))
            {
                _volleyHit.Clear();
                int count = (IsBare ? _config.StonesBare : _config.Stones) + _config.StonesMore * Mathf.Max(0, _standing - 2);
                Vector3 feet = Position - Facing * 1.4f;
                for (int i = 0; i < count; i++)
                {
                    Vector3 way = Quaternion.AngleAxis((i - (count - 1) * 0.5f) * _config.StoneSpread, Vector3.up) * -Facing;
                    _stones.Add(new MillHareStone(_stoneId++, feet + Vector3.up * StoneHeight, way * _config.StoneSpeed));
                }

                _events.Add(new HareEvent(HareEventKind.StonesOut, feet));
            }

            NextIfOver(players);
        }

        /// <summary>Somebody parried this stone: it flies back where it came from.</summary>
        public void ParriedStone(int id)
        {
            foreach (MillHareStone stone in _stones)
            {
                if (stone.Id == id)
                {
                    stone.Returned = true;
                    stone.Spent = false;
                }
            }
        }

        void TickStones(float dt, IReadOnlyList<BossTarget> players)
        {
            for (int i = _stones.Count - 1; i >= 0; i--)
            {
                MillHareStone stone = _stones[i];
                if (stone.Spent)
                {
                    _stones.RemoveAt(i);
                    continue;
                }

                if (stone.Returned)
                {
                    Vector3 home = Position + Vector3.up * (Height + 0.8f);
                    stone.Velocity = (home - stone.Position).normalized * (_config.StoneSpeed * 1.5f);
                    stone.Position = Vector3.MoveTowards(stone.Position, home, stone.Velocity.magnitude * dt);
                    if ((stone.Position - home).magnitude < 1.1f)
                    {
                        _stones.RemoveAt(i);
                        _events.Add(new HareEvent(HareEventKind.StoneHome, stone.Position, null, stone.Id));
                        if (Phase != HarePhase.Shed && Phase != HarePhase.Reel)
                        {
                            Reel();
                        }
                    }

                    continue;
                }

                Vector3 from = stone.Position;
                stone.Position += stone.Velocity * dt;
                foreach (BossTarget player in players)
                {
                    float feet = player.Position.y - _floor;
                    if (player.Alive && !_volleyHit.Contains(player.Id) && feet < StoneHeight + _config.StoneRadius * 0.8f
                        && Off(Flat(player.Position), Flat(from), Flat(stone.Position)) <= _config.StoneRadius + PlayerWidth)
                    {
                        // Nobody takes two of a volley.
                        _volleyHit.Add(player.Id);
                        stone.Spent = true;
                        _events.Add(new HareEvent(HareEventKind.StoneHit, stone.Position, new[] { player.Id }, stone.Id));
                        break;
                    }
                }

                if (!stone.Spent && (Flat(stone.Position) - _centre).magnitude > _config.RimRadius)
                {
                    _stones.RemoveAt(i);
                    _events.Add(new HareEvent(HareEventKind.StoneBroke, stone.Position, null, stone.Id));
                }
            }
        }

        // ---- Off the wall -------------------------------------------------------------------------------------------------

        /// <summary>A place on the wall it can reach, with room for the dive; not in a gate, nor where the coping is broken.</summary>
        Vector3 RimSpot(IReadOnlyList<BossTarget> players)
        {
            Vector3 target = Find(players, TargetId, out BossTarget found) ? Flat(found.Position) : _centre;
            Vector3 best = Position;
            float least = float.MaxValue;
            for (int angle = 0; angle < 360; angle += 15)
            {
                if (Mathf.Abs(Mathf.DeltaAngle(angle, 90f)) < 22f || Mathf.Abs(Mathf.DeltaAngle(angle, 270f)) < 22f || Mathf.Abs(Mathf.DeltaAngle(angle, 35f)) < 12f)
                {
                    continue;
                }

                Vector3 spot = _centre + new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad), 0f, Mathf.Sin(angle * Mathf.Deg2Rad)) * _config.RimRadius;
                float room = (spot - target).magnitude;
                float cost = Mathf.Max(0f, 8f - room) * 2f + (spot - Position).magnitude * 0.5f + (float)_random.NextDouble() * 3f;
                if (cost < least)
                {
                    least = cost;
                    best = spot;
                }
            }

            return best;
        }

        void TickPerch(IReadOnlyList<BossTarget> players)
        {
            TargetLocked = Share > 0.8f;
            if (!TargetLocked && (Find(players, TargetId, out BossTarget target) || PickTarget(players) && Find(players, TargetId, out target)))
            {
                float flight = (Flat(target.Position) - Position).magnitude / _config.DiveSpeed;
                Vector3 aim = Watch.Ahead(target, PhaseLength - PhaseTime + flight, _config.Lead) - Position;
                Face(aim);
                LandsAt = Position + Facing * Mathf.Min(aim.magnitude + 3f, Room(Position, Facing));
            }

            if (Over)
            {
                Dives++;
                TargetLocked = true;
                Leave(LandsAt, 0f);
                Enter(HarePhase.Dive, Mathf.Max(0.1f, (_to - _from).magnitude / _config.DiveSpeed));
            }
        }

        /// <summary>How far it can go this way before it leaves the court.</summary>
        float Room(Vector3 from, Vector3 way)
        {
            Vector3 off = from - _centre;
            float radius = _config.ArenaRadius - 1f, along = Vector3.Dot(off, way);
            float root = along * along - (off.sqrMagnitude - radius * radius);
            return root > 0f ? Mathf.Max(1f, Mathf.Sqrt(root) - along) : 1f;
        }

        void TickDive(IReadOnlyList<BossTarget> players)
        {
            Vector3 feet = Position + Facing * 1.2f;
            Fly(0.3f);
            List<int> hits = null;
            foreach (BossTarget player in players)
            {
                if (player.Alive && !_struck.Contains(player.Id) && player.Position.y - _floor < Height + _config.BodyHeight
                    && Off(Flat(player.Position), feet, Position + Facing * 1.2f) <= _config.DiveWidth)
                {
                    _struck.Add(player.Id);
                    (hits = hits ?? new List<int>()).Add(player.Id);
                }
            }

            if (hits != null)
            {
                _events.Add(new HareEvent(HareEventKind.Dive, Position, hits));
            }

            if (!Over)
            {
                return;
            }

            bool struck = _struck.Count > 0;
            Position = ClampToCourt(Position);
            Height = 0f;
            TargetLocked = false;
            if (struck || _chain.Count > 0 || Chain.GoesOn)
            {
                Leaping = HareLeap.Small;
                Enter(HarePhase.Recover, _config.SmallRecover * 2f);
            }
            else
            {
                Enter(HarePhase.Splat, KickTime - KickFlop);
            }
        }

        /// <summary>How far a point is from the way between two others.</summary>
        static float Off(Vector3 point, Vector3 from, Vector3 to)
        {
            Vector3 way = to - from;
            float t = way.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector3.Dot(point - from, way) / way.sqrMagnitude) : 0f;
            return (point - from - way * t).magnitude;
        }

        // ---- Openings and the change --------------------------------------------------------------------------------------

        void Reel() => Reel(_config.ReelTime);

        void Reel(float time)
        {
            Facing = Quaternion.AngleAxis(Spin, Vector3.up) * Facing;
            Reels++;
            _openedAt = HealthLeft;
            EndRow();
            _chain.Clear();
            TargetLocked = false;
            Leave(ClampToCourt(Position - Facing * 1.2f), 0f);
            Enter(HarePhase.Reel, time);
        }

        void TickReel(IReadOnlyList<BossTarget> players)
        {
            float fall = Mathf.Clamp01(PhaseTime / ReelFall);
            Position = Vector3.Lerp(_from, _to, fall);
            Height = Mathf.Lerp(_fromHeight, 0f, fall * fall);
            if (Over || Bears(1f) < 0.001f)
            {
                // What comes next can't be parried, so one parry doesn't lead straight to another.
                _chain.Enqueue(Step.Small);
                _chain.Enqueue(Step.Big);
                Next(players);
            }
        }

        void Shed()
        {
            EndRow();
            _chain.Clear();
            Enter(HarePhase.Shed, ShedTime);
        }

        void TickShed(float before, IReadOnlyList<BossTarget> players)
        {
            if (Passes(before, ShedBurst))
            {
                IsBare = true;
                _events.Add(new HareEvent(HareEventKind.Shed, Position, Within(players, Position, _config.ShedRadius)));
            }

            Drum(before, ShedDrums);
            if (Over)
            {
                // The first thing it does without its armour is what it couldn't do in it.
                _lastChain = Name(OffTheWall);
                _chain.Enqueue(Step.Rim);
                Next(players);
            }
        }
    }
}
