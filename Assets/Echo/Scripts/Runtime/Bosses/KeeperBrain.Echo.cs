using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// Last stage: his echo has torn itself out of him and is fought alone, four times as large as he was, in two halves. The lantern comes
    /// down and sticks in the floor, a hand crosses the floor and pushes its light before it, the lantern goes round on its long chain, and
    /// beside each of them stands an echo of their own. He himself limps out of the hall meanwhile, slower and slower, and goes down on his
    /// face outside it.
    /// </summary>
    public sealed partial class KeeperBrain
    {
        readonly List<KeeperRing> _rings = new List<KeeperRing>();
        readonly List<KeeperMirror> _mirrors = new List<KeeperMirror>();
        KeeperAct? _planned;
        Vector2 _thrownFrom;
        Vector2 _manWay = Vector2.up;
        float _manTime;
        float _manLies;
        float _sweepWay = 1f;
        float _reapRest;
        float _mirrorRest;
        int _ringNumber;
        int _mirrorsFollow;

        static readonly float[] AllRound = { 0f, 15f, 30f, 45f, 60f, 75f, 90f, 105f, 120f, 135f, 150f, 165f, 180f, 195f, 210f, 225f, 240f, 255f, 270f, 285f, 300f, 315f, 330f, 345f };

        /// <summary>Which ways out of the hall are free for him (degrees, 0 toward +z).</summary>
        public IReadOnlyList<float> WaysOut { get; set; } = AllRound;

        /// <summary>He has been thrown out of his echo: a man of his own size, whom nobody strikes.</summary>
        public bool HasMan => Part == KeeperPart.Echo && (Act != KeeperAct.Tear || Time >= KeeperMoves.TearsOut);

        /// <summary>It has torn itself out of him and he still stands before it: it kicks him in a moment.</summary>
        public bool IsStillHeld => Act == KeeperAct.Tear && Time < KeeperMoves.KickAt;
        public Vector2 Man => _manTime < KeeperMoves.Flung ? Vector2.Lerp(_thrownFrom, LandsAt(_manWay), 1f - Mathf.Pow(1f - Flight, 2f)) : LandsAt(_manWay) + _manWay * ManCrawled;

        /// <summary>He goes down on one knee, gets up, and drags himself on the way he was thrown: out.</summary>
        public float ManHeading => HeadingOf(_manWay);
        public float ManSize => Mathf.Lerp(_config.SizeCrown, 1f, Flight);

        /// <summary>So long ago he was thrown, and after so long he lies down for good (s).</summary>
        public float ManTime => _manTime;
        public float ManLies => _manLies;

        /// <summary>How far he has come (m), and how far out he lands and can come at most.</summary>
        public float ManCrawled => KeeperMoves.Crawled(Mathf.Min(_manTime, _manLies) - KeeperMoves.ManSetsOut);
        public Vector2 LandsAt(Vector2 way) => way * (_radius - KeeperMoves.LandsInside);

        /// <summary>His own lantern lies beside him and burns low; then it goes out (1 to 0).</summary>
        public float ManLamp => Stage == KeeperStage.Over ? 0f : Act == KeeperAct.Fall ? Mathf.Clamp01(1f - (Time - KeeperMoves.LampDies) / 0.9f) : 1f;

        /// <summary>How far he has flown (0 to 1).</summary>
        float Flight => Mathf.Clamp01(_manTime / KeeperMoves.Flung);

        Vector2 EchoMiddle => new Vector2(0f, _config.EchoAhead);

        /// <summary>1: the hand and the lantern go round to its right; -1: to its left.</summary>
        public float SweepWay => _sweepWay;

        /// <summary>How far its body turns with the lantern, away from the way it looks (degrees): back first, then round with it.</summary>
        public float BodyTurn
        {
            get
            {
                if (Act == KeeperAct.Spin)
                {
                    return SpinTurn(Time);
                }

                if (Act != KeeperAct.Reap)
                {
                    return 0f;
                }

                float back = Mathf.SmoothStep(0f, 1f, (Time - KeeperMoves.ReapFrom + 0.6f) / 0.6f), home = 1f - Mathf.SmoothStep(0f, 1f, (Time - ReapEnds) / 0.5f);
                return (ReapOff(Time) - 150f * _sweepWay) + 150f * _sweepWay * back * home;
            }
        }

        /// <summary>Its second half: what it does comes twice, and it does more.</summary>
        public bool IsLast => Part == KeeperPart.Echo && Pieces <= 1;

        /// <summary>The rings that run out over the floor.</summary>
        public IReadOnlyList<KeeperRing> Rings => _rings;

        /// <summary>The echoes of the players themselves.</summary>
        public IReadOnlyList<KeeperMirror> Mirrors => _mirrors;

        /// <summary>The lantern sticks in the floor and can be struck out there.</summary>
        public bool IsStuck => Act == KeeperAct.Stamp && Time >= KeeperMoves.StampAt && Time < KeeperMoves.StampAt + _config.StuckTime;
        public Vector2 StuckAt => Position + Forward * _stampFar;

        /// <summary>So far ahead it brings the lantern down this time (m): where somebody stands, as far as its arm lets it.</summary>
        float _stampFar;

        /// <summary>The way the hand points while it crosses the floor (degrees, 0 toward +z), and how bright the light before it is (0 to 1).</summary>
        public float PalmHeading => Heading + PalmOff(Time);
        public float PalmLight => Act != KeeperAct.Palm ? 0f : Mathf.Clamp01((Time - 0.35f) / 0.5f) * Mathf.Clamp01((PalmEnds + 0.35f - Time) / 0.35f);

        /// <summary>The way the lantern flies on its long chain, and how far out it is (0 to 1).</summary>
        public float ReapHeading => Heading + ReapOff(Time);
        public float ReapOut => Act != KeeperAct.Reap ? 0f : Mathf.Clamp01((Time - KeeperMoves.ReapFrom + 0.2f) / 0.3f) * Mathf.Clamp01((ReapEnds + 0.3f - Time) / 0.3f);

        float PalmEnds => KeeperMoves.PalmFrom + KeeperMoves.PalmTakes * (IsLast ? 2f : 1f) + (IsLast ? KeeperMoves.PalmWaits : 0f);
        float ReapEnds => KeeperMoves.ReapFrom + KeeperMoves.ReapTakes * (KeeperMoves.ReapRounds - 1) + KeeperMoves.ReapLast;

        void ClearEcho()
        {
            _rings.Clear();
            _mirrors.Clear();
            _pasts.Clear();
            _planned = null;
            _fromOutside = _onlyOnce = false;
            _reapRest = 5f;
            _mirrorRest = 8f;
            _leapRest = 3f;
            _callRest = 6f;
            _stampFar = _config.Crush.Reach;
        }

        // ---- How it comes out of him ----------------------------------------------------------------------------------------

        /// <summary>All of that was long ago: he lies there, on the way that is nearest to this one.</summary>
        void LiesThere(float heading)
        {
            float nearest = heading, least = float.MaxValue;
            foreach (float way in WaysOut)
            {
                float off = Mathf.Abs(Mathf.DeltaAngle(way, heading));
                (nearest, least) = off < least ? (way, off) : (nearest, least);
            }

            _manWay = Way(nearest);
            _manLies = KeeperMoves.ManSetsOut + KeeperMoves.CrawlTakes;
            _manTime = _manLies + KeeperMoves.LieDown + 1f;
        }

        /// <summary>His echo has had enough, and he has as well: wherever he has come to, he lies down.</summary>
        void LiesDownNow() => _manLies = Mathf.Min(_manLies, Mathf.Max(_manTime, KeeperMoves.ManSetsOut));

        /// <summary>He is thrown toward the rim, where none of them stands and where he can get out.</summary>
        void TearsHimself()
        {
            float most = float.MinValue;
            Vector2 best = Way(HomeHeading);
            foreach (float heading in WaysOut)
            {
                Vector2 way = Way(heading), at = LandsAt(way);
                float worth = Mathf.Min((at - Position).magnitude, 14f);
                foreach (BossTarget player in _players)
                {
                    worth += Mathf.Min((at - Flat(player)).magnitude, 9f);
                    // Nor through any of them.
                    Vector2 fly = at - Position, off = Flat(player) - Position;
                    worth -= Vector2.Dot(off, fly) > 0f && Mathf.Abs(Cross(fly.normalized, off)) < 1.5f ? 12f : 0f;
                }

                if (worth > most)
                {
                    most = worth;
                    best = way;
                }
            }

            _manWay = best;
            _thrownFrom = Position;
            _manTime = 0f;
            _manLies = KeeperMoves.ManSetsOut + KeeperMoves.CrawlTakes;
            ClearEcho();
        }

        /// <summary>What goes on whatever it does: the rings run outward, and it comes to its rarer blows again.</summary>
        void TickAround(float dt)
        {
            _reapRest -= dt;
            _mirrorRest -= dt;
            _leapRest -= dt;
            _callRest -= dt;
            _awayRest -= dt;
            TickPasts(dt);
            for (int i = _rings.Count - 1; i >= 0; i--)
            {
                KeeperRing ring = _rings[i];
                float before = ring.Radius;
                ring.Radius += _config.RingSpeed * dt;
                foreach (BossTarget player in _players)
                {
                    Vector2 off = Flat(player) - ring.At;
                    bool passes = off.magnitude >= before - _config.RingHalfWidth && off.magnitude <= ring.Radius + _config.RingHalfWidth;
                    if (player.Alive && passes && player.Position.y < _config.RingHeight && ring.Caught.Add(player.Id))
                    {
                        _alone[player.Id] = 0f;
                        _hits.Add(new KeeperHit(player.Id, KeeperBlow.Ring, off.sqrMagnitude > 0.01f ? off.normalized : Forward));
                    }
                }

                if (ring.Radius > ring.Reach)
                {
                    _rings.RemoveAt(i);
                }
            }
        }

        // ---- Between two attacks --------------------------------------------------------------------------------------------

        void StalkAsEcho(in BossTarget target, float dt)
        {
            Vector2 off = Flat(target) - Position;
            float far = off.magnitude;
            Face(Flat(target), _config.EchoTurn, dt);
            // Whoever stands at the rim behind its reach needn't fear the lantern on its chain: then something else comes.
            bool comesNear = (Flat(target) - EchoMiddle).magnitude - _config.EchoRoams < _config.Reap.Reach - 1.5f;
            _planned = _planned == KeeperAct.Reap && !comesNear ? null : _planned;
            // Nor does it leap at somebody it can't come down on.
            bool gets = (Flat(target) - EchoMiddle).magnitude < _config.LeapFar + _config.Leap.Reach;
            if (_pause <= 0f && _planned == null)
            {
                _planned = Pick((KeeperAct.Stamp, Last(1.4f)), (KeeperAct.Palm, far < _config.Palm.Reach - 1f ? Twice(1.4f) : 0f), (KeeperAct.Stomp, Wanted == KeeperAct.Stomp ? 1f : 0f), (KeeperAct.Leap, _leapRest <= 0f && (gets || Wanted == KeeperAct.Leap) ? Twice(2.2f) : 0f),
                    (KeeperAct.Reap, _reapRest <= 0f && comesNear && (Wanted == KeeperAct.Reap || _last != KeeperAct.Reap) ? Mathf.Lerp(2f, 3.2f, Spent) : 0f), (KeeperAct.Mirror, _mirrorRest <= 0f && !OneIsDown ? Last(3f) : 0f), (KeeperAct.Call, _callRest <= 0f && _pasts.Count == 0 ? Last(3f) : 0f),
                    (KeeperAct.Away, IsLast && _awayRest <= 0f && _pasts.Count == 0 && !OneIsDown ? Last(6f) : 0f));
            }

            bool looks = Vector2.Angle(Forward, off) < 20f || _planned == KeeperAct.Mirror || _planned == KeeperAct.Leap || _planned == KeeperAct.Call || _planned == KeeperAct.Away;
            if (_planned != null && (_planned == KeeperAct.Reap ? far < _config.Reap.Reach - 1.5f : looks))
            {
                BeginAsEcho(_planned.Value);
                return;
            }

            // It comes nearer, and goes round them once it is there.
            Vector2 toward = far > 0.01f ? off / far : Forward;
            Vector2 side = new Vector2(toward.y, -toward.x) * _sideWay;
            float near = 1.9f * Size;
            Vector2 way = toward * Mathf.Clamp((far - near) * 0.6f, -0.6f, 1f) + side * (far < near + 2f ? 0.7f : 0.2f);
            // A leap may have taken it out to the rim: from there it comes in again.
            Vector2 home = EchoMiddle - Position;
            way = home.magnitude > _config.EchoRoams + 0.3f ? home : way;
            Vector2 to = Position + way.normalized * 0.3f;
            _sideWay = Kept(to) != to && far < near + 2f && Vector2.Dot(side, Position - EchoMiddle) > 0f ? -_sideWay : _sideWay;
            if ((Kept(to) - Position).magnitude < 0.12f)
            {
                // It can go no further that way: along the edge of its ground, it never only stands there.
                Vector2 rim = Position - EchoMiddle;
                way = new Vector2(rim.y, -rim.x) * _sideWay;
            }

            Walk(way.normalized * _config.EchoSpeed, dt);
        }

        void BeginAsEcho(KeeperAct act)
        {
            _planned = null;
            _sweepWay = Roll() < 0.5f ? 1f : -1f;
            Kindle(act == KeeperAct.Stamp ? _config.StuckFlames : 0, act == KeeperAct.Stamp ? _config.StuckFlamesAlone : 0);
            _reapRest = act == KeeperAct.Reap ? Mathf.Lerp(_config.ReapRest, _config.ReapRestLeast, Spent) : _reapRest;
            _mirrorRest = act == KeeperAct.Mirror ? _config.MirrorRest : _mirrorRest;
            _leapRest = act == KeeperAct.Leap || act == KeeperAct.Away ? _config.LeapRest : _leapRest;
            _callRest = act == KeeperAct.Call ? _config.CallRest : _callRest;
            _calls = act == KeeperAct.Call ? _config.Calls(Share, Pair, Beyond) : _calls;
            _awayRest = act == KeeperAct.Away ? _config.AwayRest : _awayRest;
            _foesGone = _onlyOnce = false;
            Attack(act);
        }

        void TickEcho(float dt)
        {
            bool found = TryFind(TargetId, out BossTarget target) && target.Alive;
            switch (Act)
            {
                case KeeperAct.Tear:
                    TickTear(dt);
                    SayGrown();
                    if (Time >= KeeperMoves.Tear)
                    {
                        Stalk(0f);
                    }

                    break;
                case KeeperAct.Stamp:
                    if (found && Time < KeeperMoves.StampAt - 0.4f)
                    {
                        Face(Flat(target), _config.EchoTurn, dt);
                        _stampFar = Mathf.Clamp((Flat(target) - Position).magnitude, _config.CrushNear, _config.Crush.Reach);
                    }

                    TickStamp();
                    break;
                case KeeperAct.Palm:
                    if (Time < KeeperMoves.PalmFrom - 0.35f)
                    {
                        // Before all of them if the hand gets to them from there; else before whoever it is after.
                        Vector2 most = BeforeMost(KeeperMoves.PalmTurn * 0.5f);
                        bool all = !found || Vector2.Angle(most - Position, Flat(target) - Position) < KeeperMoves.PalmTurn * 0.5f - 10f;
                        Face(all && !OneIsDown || !found ? most : Flat(target), _config.EchoTurn, dt);
                    }

                    TickPalm();
                    break;
                case KeeperAct.Reap:
                    if (found && Time < KeeperMoves.ReapFrom - 0.2f)
                    {
                        StepTo(target, _config.EchoSpeed, 1.6f * Size, dt);
                    }

                    TickReap();
                    break;
                case KeeperAct.Mirror:
                    TickMirrors(dt);
                    break;
                case KeeperAct.Stomp:
                    TickStomp(target, found, dt);
                    break;
                case KeeperAct.Leap:
                    TickLeap(target, found, dt);
                    break;
                case KeeperAct.Call:
                    TickCall(target, found, dt);
                    break;
                case KeeperAct.Away:
                    TickAway(target, found, dt);
                    break;
                case KeeperAct.Rouse:
                    if (Passed(KeeperMoves.RouseAt))
                    {
                        Say(KeeperEventKind.Roused);
                    }

                    if (Time >= KeeperMoves.Rouse)
                    {
                        Stalk(0f);
                    }

                    break;
                case KeeperAct.Fall:
                    if (Passed(KeeperMoves.ShatterAt))
                    {
                        Say(KeeperEventKind.Shattered);
                    }

                    if (Passed(KeeperMoves.ShowsHim))
                    {
                        Say(KeeperEventKind.ShowsHim, Man, 0);
                    }

                    if (Passed(KeeperMoves.LampDies))
                    {
                        Say(KeeperEventKind.LampDies, Man, 0);
                    }

                    if (Time > KeeperMoves.LampDies)
                    {
                        LampsTurned = Mathf.MoveTowards(LampsTurned, 0f, dt / 2f);
                    }

                    if (Time >= KeeperMoves.Fall)
                    {
                        Stage = KeeperStage.Over;
                        Say(KeeperEventKind.Ended, Man, 0);
                        Do(KeeperAct.Idle);
                    }

                    break;
            }
        }

        /// <summary>So far behind him it stands: as far as its foot gets, as large as it is by then (m).</summary>
        const float KickFar = 1.7f;

        /// <summary>It tears itself out of him, steps behind him, kicks him to the rim, and comes to where it is seen whole.</summary>
        void TickTear(float dt)
        {
            if (Passed(KeeperMoves.TearsOut))
            {
                Say(KeeperEventKind.Torn);
            }

            if (Passed(KeeperMoves.KickAt))
            {
                Say(KeeperEventKind.Kicked, _thrownFrom, 0);
            }

            if (Time < KeeperMoves.KickEnds)
            {
                Heading = Mathf.Repeat(Mathf.MoveTowardsAngle(Heading, ManHeading, 200f * dt), 360f);
                Position = _thrownFrom - _manWay * (KickFar * Mathf.SmoothStep(0f, 1f, (Time - KeeperMoves.TearsOut) / 0.5f));
                return;
            }

            Vector2 home = EchoMiddle - Position;
            if (home.magnitude > _config.EchoRoams)
            {
                Walk(home.normalized * Mathf.Min(_config.EchoSpeed * 1.3f, (home.magnitude - _config.EchoRoams) / dt), dt);
            }

            Face(Between(), 90f, dt);
        }

        // ---- The lantern in the floor ---------------------------------------------------------------------------------------

        void TickStamp()
        {
            if (Passed(KeeperMoves.StampAt))
            {
                SendRing(StuckAt, _config.Ring.Reach);
                foreach (BossTarget player in _players)
                {
                    // The lantern, and the end of its chain that comes down with it.
                    Vector2 at = Flat(player);
                    if (player.Alive && ((at - StuckAt).magnitude <= _config.CrushHalf + BodyReach || OffLine(at, StuckAt - Forward * _config.CrushLong, StuckAt) <= _config.CrushLane + BodyReach))
                    {
                        Catch(player, KeeperBlow.Crush, 0, Right * (Vector2.Dot(at - Position, Right) < 0f ? -1f : 1f));
                    }
                }
            }

            if (IsLast && Passed(KeeperMoves.StampAt + _config.RingAgain))
            {
                SendRing(StuckAt, _config.Ring.Reach);
            }

            EndsAfter(KeeperMoves.StampAt + _config.StuckTime, KeeperMoves.StampOut);
        }

        KeeperRing SendRing(Vector2 from, float reach)
        {
            var ring = new KeeperRing(_ringNumber++, from, reach);
            _rings.Add(ring);
            Say(KeeperEventKind.RingSent, from, ring.Number);
            return ring;
        }

        /// <summary>A blow on the lantern while it sticks in the floor: a flame goes out, and it hurts the echo as well. With the last flame it falls.</summary>
        public bool StrikeLantern(int player, float damage, bool heavy, out float counted)
        {
            counted = 0f;
            if (Stage != KeeperStage.Fight || !IsStuck)
            {
                return false;
            }

            counted = Hurt(damage * _config.ShutShare);
            _striker = player;
            if (!IsDark)
            {
                PutOut(heavy);
            }

            return true;
        }

        // ---- The hand, and the lantern on its long chain --------------------------------------------------------------------

        float PalmOff(float time)
        {
            float there = Mathf.Clamp01((time - KeeperMoves.PalmFrom) / KeeperMoves.PalmTakes);
            float back = IsLast ? Mathf.Clamp01((time - KeeperMoves.PalmFrom - KeeperMoves.PalmTakes - KeeperMoves.PalmWaits) / KeeperMoves.PalmTakes) : 0f;
            return (there - back - 0.5f) * KeeperMoves.PalmTurn * _sweepWay;
        }

        void TickPalm()
        {
            float again = KeeperMoves.PalmFrom + KeeperMoves.PalmTakes + KeeperMoves.PalmWaits;
            bool second = IsLast && Time >= again;
            if (Passed(KeeperMoves.PalmFrom) || IsLast && Passed(again))
            {
                Say(KeeperEventKind.Sweeps, second ? 1 : 0);
            }

            if (During(new Vector2(KeeperMoves.PalmFrom, KeeperMoves.PalmFrom + KeeperMoves.PalmTakes)) || second && Time <= PalmEnds)
            {
                Sweep(KeeperBlow.Palm, second ? 1 : 0, Heading + PalmOff(_before), Heading + PalmOff(Time), _config.Palm.Reach, _config.PalmHalf, _config.PalmHeight);
            }

            EndsAfter(PalmEnds, _config.Palm.After);
        }

        /// <summary>So far round it has gone: every round once about it, the last one faster.</summary>
        float ReapOff(float time)
        {
            float slow = KeeperMoves.ReapTakes * (KeeperMoves.ReapRounds - 1), gone = Mathf.Max(0f, time - KeeperMoves.ReapFrom);
            float turns = Mathf.Min(gone, slow) / KeeperMoves.ReapTakes + Mathf.Clamp01((gone - slow) / KeeperMoves.ReapLast);
            // It begins behind it, where the whirl lets it go.
            return (150f + turns * 360f) * _sweepWay;
        }

        /// <summary>Half as wide the lantern is that goes round (m).</summary>
        const float ReapHalf = 0.2f;

        /// <summary>How far out it flies: the last round it draws the chain in, against whoever has stepped inside.</summary>
        public float ReapWide(float time) => Mathf.Lerp(_config.Reap.Reach, _config.ReapNear, Mathf.SmoothStep(0f, 1f, (time - KeeperMoves.ReapFrom - KeeperMoves.ReapTakes * (KeeperMoves.ReapRounds - 1) + 0.12f) / 0.24f));

        /// <summary>The chain rises from the lantern to its hand: nearer than this they stand under it.</summary>
        float ReapInner(float time) => 1f + (ReapWide(time) - 1f) * ReapLow;
        const float ReapLow = 0.72f;

        int ReapRound(float time) => time < KeeperMoves.ReapFrom + KeeperMoves.ReapTakes * (KeeperMoves.ReapRounds - 1) ? 0 : 1;

        void TickReap()
        {
            if (Passed(KeeperMoves.ReapFrom) || ReapRound(_before) != ReapRound(Time))
            {
                Say(KeeperEventKind.Sweeps, ReapRound(Time));
            }

            if (Time >= KeeperMoves.ReapFrom && _before <= ReapEnds)
            {
                Sweep(KeeperBlow.Reap, ReapRound(Time), Heading + ReapOff(_before), Heading + ReapOff(Time), ReapWide(Time), ReapHalf, _config.ReapHeight, ReapInner(Time));
            }

            EndsAfter(ReapEnds, _config.Reap.After);
        }

        /// <summary>Something long and low goes round it from one heading to another.</summary>
        void Sweep(KeeperBlow blow, int which, float from, float to, float reach, float half, float height, float inner = 0f)
        {
            foreach (BossTarget player in _players)
            {
                Vector2 off = Flat(player) - Position;
                float along = off.magnitude;
                if (!player.Alive || player.Position.y >= height || along > reach + BodyReach || along < Mathf.Max(0.01f, inner - BodyReach))
                {
                    continue;
                }

                float wide = Mathf.Min(70f, Mathf.Atan2(half + BodyReach, along) * Mathf.Rad2Deg);
                if (Mathf.Abs(Mathf.DeltaAngle(HeadingOf(off), (from + to) * 0.5f)) <= Mathf.Abs(to - from) * 0.5f + wide)
                {
                    Catch(player, blow, which, off);
                }
            }
        }

        /// <summary>It counts as <see cref="Sweep"/> does: only what is going to touch them there, once in each round.</summary>
        float TimeToReap(int id, Vector2 off)
        {
            // Until it lets go it may still come a little nearer.
            float along = off.magnitude, nearer = Time < KeeperMoves.ReapFrom - 0.2f ? 0.75f : 0f;
            if (along > _config.Reap.Reach + BodyReach + nearer)
            {
                return -1f;
            }

            const float step = 1f / 60f;
            float bearing = HeadingOf(off) - Heading, wide = Mathf.Min(70f, Mathf.Atan2(ReapHalf + BodyReach, along) * Mathf.Rad2Deg);
            for (float t = Mathf.Max(Time, KeeperMoves.ReapFrom); t < Mathf.Min(Time + 1.4f, ReapEnds); t += step)
            {
                float from = ReapOff(t), to = ReapOff(t + step);
                if (along <= ReapWide(t) + BodyReach + nearer && along >= ReapInner(t) - BodyReach && Mathf.Abs(Mathf.DeltaAngle(bearing, (from + to) * 0.5f)) <= Mathf.Abs(to - from) * 0.5f + wide && !_caught.Contains(CaughtAs(id, ReapRound(t))))
                {
                    return t - Time;
                }
            }

            return -1f;
        }

        // ---- Their own echoes -----------------------------------------------------------------------------------------------

        void TickMirrors(float dt)
        {
            Face(Between(), _config.EchoTurn * 0.4f, dt);
            if (Passed(KeeperMoves.MirrorsCome))
            {
                _mirrors.Clear();
                float later = 0f;
                foreach (BossTarget player in _players)
                {
                    if (!player.Alive)
                    {
                        continue;
                    }

                    AddMirror(player, KeeperMoves.MirrorStrikes + later);
                    if (!Pair || IsLast && Beyond == 0)
                    {
                        AddMirror(player, KeeperMoves.MirrorStrikes + later + (Pair ? KeeperMoves.MirrorAgain : KeeperMoves.MirrorLaterAlone));
                    }

                    later += KeeperMoves.MirrorLater;
                }

                _mirrorsFollow = IsLast && Beyond > 0 ? _mirrors.Count : 0;
                Say(KeeperEventKind.MirrorsCome, _mirrors.Count);
            }

            bool over = Time > KeeperMoves.MirrorsCome;
            for (int i = 0; i < _mirrors.Count; i++)
            {
                KeeperMirror mirror = _mirrors[i];
                TickMirror(mirror, dt);
                over &= mirror.Struck && Time > mirror.StrikesAt + 0.3f;
                if (i < _mirrorsFollow && Passed(mirror.StrikesAt + KeeperMoves.MirrorFollowsIn) && TryFind(mirror.Player, out BossTarget still) && still.Alive)
                {
                    // For three or four each one's second comes only when their first is gone: never more of them than there are players.
                    AddMirror(still, mirror.StrikesAt + KeeperMoves.MirrorFollows);
                    over = false;
                }
            }

            if (over)
            {
                int held = 0;
                bool all = _mirrors.Count > 0;
                foreach (BossTarget player in _standing)
                {
                    List<KeeperMirror> own = _mirrors.FindAll(one => one.Player == player.Id);
                    int parried = own.FindAll(one => one.Parried).Count;

                    // One that their own echo has met counts for something; only a parry counts for all of it.
                    held += own.Exists(one => one.Parried || one.Broken) ? 1 : 0;
                    all &= own.Count == 0 || parried >= (Pair ? 1 : own.Count);
                }

                _mirrors.Clear();
                if (held > 0)
                {
                    OpenUp(all ? KeeperOpening.Mirrored : KeeperOpening.HalfMirrored, all ? 0f : ForSome(held, _standing.Count, _config.OpenHalfMirrored, _config.OpenMirrored));
                }
                else
                {
                    Rests(_config.Mirror.After);
                }
            }
        }

        /// <summary>It comes out of the air three metres off, on a side where there is floor.</summary>
        void AddMirror(in BossTarget player, float strikes)
        {
            Vector2 at = Flat(player);
            float turn = Roll() * 360f;
            Vector2 way = Way(turn);
            for (int i = 0; i < 8 && (at + way * KeeperMoves.MirrorFrom).magnitude > _radius - 0.6f; i++)
            {
                way = Way(turn + i * 45f);
            }

            _mirrors.Add(new KeeperMirror(_mirrors.Count, player.Id, way, strikes) { At = at + way * KeeperMoves.MirrorFrom, Heading = HeadingOf(-way) });
        }

        void TickMirror(KeeperMirror mirror, float dt)
        {
            if (mirror.Struck || !TryFind(mirror.Player, out BossTarget player) || !player.Alive)
            {
                // Whoever is down is let go.
                mirror.Struck = true;
                return;
            }

            float dash = mirror.StrikesAt - KeeperMoves.MirrorDash;
            Vector2 there = Flat(player);
            if (Time < dash)
            {
                // It keeps beside them, whatever they do.
                mirror.At = Vector2.MoveTowards(mirror.At, there + mirror.Side * KeeperMoves.MirrorFrom, 9f * dt);
                mirror.Heading = HeadingOf(there - mirror.At);
                mirror.Aim = there + (mirror.At - there).normalized * 1.2f;
                return;
            }

            // From here on it goes where they were: a step aside is enough.
            mirror.At = Vector2.MoveTowards(mirror.At, mirror.Aim, KeeperMoves.MirrorFrom / KeeperMoves.MirrorDash * dt);
            if (Time < mirror.StrikesAt)
            {
                return;
            }

            mirror.Struck = true;
            Say(KeeperEventKind.MirrorStrikes, mirror.At, mirror.Number);
            Vector2 off = there - mirror.At;
            if (player.Alive && off.magnitude <= _config.Mirror.Reach && (off.magnitude < 0.5f || Vector2.Angle(Way(mirror.Heading), off) < 75f))
            {
                Catch(player, KeeperBlow.Mirror, mirror.Number, off);
            }
        }

        void ParriedMirror(int player)
        {
            // Always the one that has just struck.
            KeeperMirror mirror = _mirrors.FindLast(one => one.Player == player && one.Struck && !one.Parried && !one.Broken);
            if (mirror != null)
            {
                mirror.Parried = true;
                Say(KeeperEventKind.MirrorBreaks, mirror.At, mirror.Number);
            }
        }

        /// <summary>An echo of theirs has struck one of them: it strikes nobody any more.</summary>
        /// <returns>False: there was nothing left to break.</returns>
        public bool BreakMirror(int number)
        {
            KeeperMirror mirror = Act == KeeperAct.Mirror ? _mirrors.Find(one => one.Number == number) : null;
            if (mirror == null || mirror.Struck)
            {
                return false;
            }

            mirror.Struck = mirror.Broken = true;
            Say(KeeperEventKind.MirrorBreaks, mirror.At, mirror.Number);
            return true;
        }

        float TimeToMirror(int id)
        {
            float soonest = -1f;
            foreach (KeeperMirror mirror in _mirrors)
            {
                float left = mirror.StrikesAt - Time;
                if (mirror.Player == id && !mirror.Struck && (soonest < 0f || left < soonest))
                {
                    soonest = left;
                }
            }

            return soonest;
        }
    }
}
