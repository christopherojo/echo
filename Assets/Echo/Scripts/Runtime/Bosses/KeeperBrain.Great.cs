using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// What else the great echo does: a foot that comes down, a leap out of sight, echoes of bosses they have beaten, and in its second half a
    /// while outside the hall, from where it strikes in while a few foes fight for it.
    /// </summary>
    public sealed partial class KeeperBrain
    {
        static readonly int PastKinds = System.Enum.GetValues(typeof(KeeperPastKind)).Length;

        readonly List<KeeperPast> _pasts = new List<KeeperPast>();
        bool _roused;
        bool _fromOutside;
        bool _foesGone;
        float _leapRest;
        float _callRest;
        float _awayRest;
        int _pastNumber;
        int _lastPast = -1;
        Vector2 _leapFrom;
        Vector2 _leapTo;

        /// <summary>Echoes of beaten bosses that are there now.</summary>
        public IReadOnlyList<KeeperPast> Pasts => _pasts;

        /// <summary>The only one that comes, for tests and for looking at it.</summary>
        public KeeperPastKind? WantedPast { get; set; }

        /// <summary>It has roared: half of its strength is gone.</summary>
        public bool IsRoused => _roused && Part == KeeperPart.Echo && (Act != KeeperAct.Rouse || Time >= KeeperMoves.RouseAt);

        /// <summary>How high its feet are above the floor (m); below it while it stands outside in the deep.</summary>
        public float Lift
        {
            get
            {
                switch (Act)
                {
                    case KeeperAct.Pounce:
                        float share = Mathf.Clamp01((Time - KeeperMoves.PounceUp) / (KeeperMoves.PounceAt - KeeperMoves.PounceUp));
                        return 4f * KeeperMoves.PounceHigh * share * (1f - share);
                    case KeeperAct.Leap:
                        int which = LeapNow;
                        return LiftAt(LeapUp(which), LeapLands(which), _fromOutside ? -Deep : 0f);
                    case KeeperAct.Away:
                        float gone = Mathf.Clamp01((Time - KeeperMoves.AwayUp) / (KeeperMoves.AwayGoes - KeeperMoves.AwayUp));
                        return Mathf.Lerp(0f, -Deep, gone) + 4f * 7f * gone * (1f - gone);
                    default:
                        return 0f;
                }
            }
        }

        /// <summary>Outside it stands so deep: up to its waist (m).</summary>
        float Deep => 0.95f * Size;

        float LiftAt(float up, float lands, float from) => Time < up ? from
            : Time < up + KeeperMoves.LeapRises ? Mathf.Lerp(from, KeeperMoves.LeapHigh, (Time - up) / KeeperMoves.LeapRises)
            : KeeperMoves.LeapHigh * Mathf.Clamp01((lands - Time) / KeeperMoves.LeapFalls);

        /// <summary>It has left the floor and stands beyond the edge.</summary>
        public bool IsOutside => Act == KeeperAct.Away && Time >= KeeperMoves.AwayUp || Act == KeeperAct.Leap && _fromOutside && Time < LeapUp(0);

        /// <summary>Foes may come now and fight for it.</summary>
        public bool WantsFoes => Act == KeeperAct.Away && Time >= KeeperMoves.AwayGoes && Time < KeeperMoves.AwayGoes + _config.AwayTime - 3f;

        /// <summary>All of them that were to come have fallen: it climbs back sooner.</summary>
        public void FoesAreGone() => _foesGone |= Act == KeeperAct.Away;

        /// <summary>Its shadow on the floor, and that of the lantern when it comes in from outside: where, how wide (m), how dark (0 to 1).</summary>
        public Vector2 ShadowAt => _leapTo;
        public float ShadowWide => Act == KeeperAct.Away ? _config.StrikeIn.Reach : _config.Leap.Reach;
        public float ShadowDark
        {
            get
            {
                if (Act == KeeperAct.Leap)
                {
                    float up = LeapUp(LeapNow) + 0.15f, lands = LeapLands(LeapNow);
                    return Time < up || Time >= lands ? 0f : Mathf.Lerp(0.35f, 1f, (Time - up) / (lands - up));
                }

                float since = SinceStrikeIn;
                return since < 0f || since >= KeeperMoves.StrikeInAt ? 0f : Mathf.Lerp(0.3f, 1f, since / KeeperMoves.StrikeInAt);
            }
        }

        // ---- The foot -------------------------------------------------------------------------------------------------------

        /// <summary>The king's foot, or the great echo's.</summary>
        LanternKeeperConfig.Blow Foot => Part == KeeperPart.Echo ? _config.GreatStomp : _config.Stomp;
        public float StompAt => Part == KeeperPart.Echo ? KeeperMoves.GreatStompAt : KeeperMoves.StompAt;

        /// <summary>It comes down once more.</summary>
        public bool StompsTwice => IsLast;

        void TickStomp(in BossTarget target, bool found, float dt)
        {
            if (found && Time < StompAt - 0.3f)
            {
                Face(Flat(target), Part == KeeperPart.Echo ? _config.EchoTurn : _config.CrownTurn, dt);
            }

            float last = StompAt + (StompsTwice ? KeeperMoves.StompAgain : 0f);
            if (Passed(StompAt) || StompsTwice && Passed(last))
            {
                Vector2 foot = Position + Forward * (0.4f * Size) + Right * (0.12f * Size);
                Say(KeeperEventKind.Came, foot, Time >= last ? 1 : 0);
                SendRing(foot, Foot.Reach);
            }

            EndsAfter(last, Foot.After);
        }

        // ---- The leap -------------------------------------------------------------------------------------------------------

        /// <summary>In its second half it leaps again at once, at the other one if there is one.</summary>
        int Leaps => IsLast && !_onlyOnce ? 2 : 1;
        bool _onlyOnce;

        /// <summary>The first leap or the second one, and when each leaves the floor and comes down (s).</summary>
        public int LeapNow => Leaps > 1 && Time >= LeapLands(0) ? 1 : 0;
        public float LeapUp(int which) => which == 0 ? KeeperMoves.LeapCrouch : LeapLands(0) + KeeperMoves.LeapCrouchAgain;
        public float LeapLands(int which) => LeapUp(which) + (which == 0 ? KeeperMoves.LeapFollows : KeeperMoves.LeapFollowsAgain) + KeeperMoves.LeapStays;

        void TickLeap(in BossTarget target, bool found, float dt)
        {
            for (int which = 0; which < Leaps; which++)
            {
                if (Passed(LeapUp(which)))
                {
                    Say(KeeperEventKind.LeapsUp, Position, which);
                    _leapFrom = _leapTo = _fromOutside ? EchoMiddle : Position;
                }

                if (Passed(LeapLands(which)))
                {
                    Land(which);
                }
            }

            int now = LeapNow;
            float up = LeapUp(now), stays = LeapLands(now) - KeeperMoves.LeapStays;
            if (found && Time < up && !_fromOutside)
            {
                Face(Flat(target), _config.EchoTurn, dt);
            }

            // The shadow follows somebody, and then stays: from there on they can leave it.
            if (found && Time >= up && Time < stays)
            {
                float quick = Mathf.Max(_config.LeapFollows, (Flat(target) - _leapFrom).magnitude / (stays - up));
                _leapTo = EchoMiddle + Vector2.ClampMagnitude(Vector2.MoveTowards(_leapTo, Flat(target), quick * dt) - EchoMiddle, _config.LeapFar);
            }

            if (Time >= up + KeeperMoves.LeapRises && Time < LeapLands(now))
            {
                Position = _leapTo;
            }

            EndsAfter(LeapLands(Leaps - 1), _config.Leap.After);
        }

        void Land(int which)
        {
            Position = _leapTo;
            _fromOutside = false;
            Say(KeeperEventKind.Lands, Position, which);
            Crushes(KeeperBlow.Leap, which, Position, _config.Leap.Reach, _config.Ring.Reach);
            if (which + 1 < Leaps && Pair)
            {
                TargetId = OtherThan(TargetId).Id;
            }
        }

        BossTarget OtherThan(int player) => _standing[0].Id == player ? _standing[1] : _standing[0];

        /// <summary>Something great comes down there: whoever is under it is crushed, and a ring runs out for all the others.</summary>
        void Crushes(KeeperBlow blow, int which, Vector2 at, float wide, float ringReach)
        {
            KeeperRing ring = SendRing(at, ringReach);
            foreach (BossTarget player in _players)
            {
                Vector2 off = Flat(player) - at;
                if (player.Alive && off.magnitude <= wide + BodyReach)
                {
                    Catch(player, blow, which, off);
                    ring.Caught.Add(player.Id);
                }
            }
        }

        // ---- Echoes of those they have beaten -------------------------------------------------------------------------------

        void TickCall(in BossTarget target, bool found, float dt)
        {
            float last = KeeperMoves.CallAt + (IsLast ? KeeperMoves.CallAgain : 0f);
            if (found)
            {
                Face(Flat(target), _config.EchoTurn * 0.4f, dt);
                if (Passed(KeeperMoves.CallAt))
                {
                    Summon(target);
                }

                if (IsLast && Passed(last))
                {
                    Summon(Pair ? OtherThan(target.Id) : target);
                }
            }

            if (Time >= last + KeeperMoves.CallOut)
            {
                // It leaves them a moment with it, and then comes as well.
                Stalk(IsLast ? 0.5f : 1.3f);
            }
        }

        /// <summary>Any of them, but never the same one twice in a row.</summary>
        void Summon(in BossTarget target)
        {
            int kind = _random.Next(_lastPast < 0 ? PastKinds : PastKinds - 1);
            kind += _lastPast >= 0 && kind >= _lastPast ? 1 : 0;
            _lastPast = WantedPast != null ? (int)WantedPast.Value : kind;
            var past = new KeeperPast(_pastNumber++, (KeeperPastKind)_lastPast, target.Id, Flat(target), Roll(), _radius);
            _pasts.Add(past);
            Say(KeeperEventKind.PastCame, past.At, past.Number);
        }

        void TickPasts(float dt)
        {
            for (int i = _pasts.Count - 1; i >= 0; i--)
            {
                KeeperPast past = _pasts[i];
                if (past.Tick(dt, _players, (id, push) => PastHits(past, id, push)))
                {
                    Say(KeeperEventKind.PastStrikes, past.At, past.Number);
                }

                if (past.IsOver)
                {
                    _pasts.RemoveAt(i);
                    Say(KeeperEventKind.PastGone, past.At, past.Number);
                }
            }
        }

        void PastHits(KeeperPast past, int player, Vector2 push)
        {
            _alone[player] = 0f;
            _hits.Add(new KeeperHit(player, KeeperBlow.Past, push.sqrMagnitude > 0.0001f ? push.normalized : Forward, past.Number));
        }

        /// <summary>It breaks, and that goes through the one who called it.</summary>
        void ParriedPast(int number)
        {
            KeeperPast past = _pasts.Find(one => one.Number == number);
            if (past == null || past.Broken || Stage != KeeperStage.Fight)
            {
                return;
            }

            past.Break();
            if (CanBeStruck && Act != KeeperAct.Open && Act != KeeperAct.Rouse)
            {
                OpenUp(KeeperOpening.HalfMirrored);
            }
        }

        void BreakPasts()
        {
            foreach (KeeperPast past in _pasts)
            {
                past.Break();
            }
        }

        // ---- Outside --------------------------------------------------------------------------------------------------------

        /// <summary>There it stands: north of the hall, where they see it.</summary>
        Vector2 Outside => new Vector2(0f, _radius + 1.1f * Size);

        /// <summary>So long ago the lantern set out on its way in from there, or -1 (s).</summary>
        public float SinceStrikeIn
        {
            get
            {
                float since = Time - KeeperMoves.AwayGoes - _config.AwayStrikesFirst;
                if (Act != KeeperAct.Away || since < 0f)
                {
                    return -1f;
                }

                float round = Mathf.Floor(since / _config.AwayStrikesEvery) * _config.AwayStrikesEvery;
                bool rests = round + _config.AwayStrikesFirst + KeeperMoves.StrikeInAt + KeeperMoves.StrikeInOut > _config.AwayTime || since - round > KeeperMoves.StrikeInAt + KeeperMoves.StrikeInOut;
                return rests ? -1f : since - round;
            }
        }

        void TickAway(in BossTarget target, bool found, float dt)
        {
            if (Time < KeeperMoves.AwayUp)
            {
                _leapFrom = Position;
                Face(Outside, _config.EchoTurn * 1.6f, dt);
                return;
            }

            if (Passed(KeeperMoves.AwayUp))
            {
                Say(KeeperEventKind.LeapsUp, Position, 0);
            }

            Position = Vector2.Lerp(_leapFrom, Outside, (Time - KeeperMoves.AwayUp) / (KeeperMoves.AwayGoes - KeeperMoves.AwayUp));
            if (Time < KeeperMoves.AwayGoes)
            {
                return;
            }

            if (Passed(KeeperMoves.AwayGoes))
            {
                Say(KeeperEventKind.GoneOut);
            }

            Face(found ? Flat(target) : Vector2.zero, _config.EchoTurn, dt);
            TickStrikeIn(target, found, dt);
            if (Time >= KeeperMoves.AwayGoes + _config.AwayTime || _foesGone && SinceStrikeIn < 0f)
            {
                Say(KeeperEventKind.ComesBack);
                _fromOutside = _onlyOnce = true;
                Do(KeeperAct.Leap);
                Say(KeeperEventKind.Winds, (int)KeeperAct.Leap);
            }
        }

        /// <summary>The lantern hangs over somebody, stays there, and comes down.</summary>
        void TickStrikeIn(in BossTarget target, bool found, float dt)
        {
            float since = SinceStrikeIn;
            if (since < 0f)
            {
                return;
            }

            if (since < dt)
            {
                _caught.Clear();
                ChooseTarget();
                _leapTo = TryFind(TargetId, out BossTarget first) ? Flat(first) : Vector2.zero;
                Say(KeeperEventKind.StrikesIn, _leapTo, 0);
            }
            else if (found && since < KeeperMoves.StrikeInAims)
            {
                _leapTo = Vector2.MoveTowards(_leapTo, Flat(target), _config.LeapFollows * dt);
            }

            if (since >= KeeperMoves.StrikeInAt && since - dt < KeeperMoves.StrikeInAt)
            {
                Say(KeeperEventKind.Came, _leapTo, 2);
                Crushes(KeeperBlow.StrikeIn, 0, _leapTo, _config.StrikeIn.Reach, _config.StrikeInRing);
            }
        }
    }
}
