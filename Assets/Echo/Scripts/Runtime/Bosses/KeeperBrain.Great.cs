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
        readonly float[] _hangs = new float[2];
        float _lastHang;
        int _calls = 1;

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
            : KeeperMoves.LeapHigh * Mathf.Clamp01((lands - Time) / _config.LeapFalls);

        /// <summary>It has left the floor and stands beyond the edge.</summary>
        public bool IsOutside => Act == KeeperAct.Away && Time >= KeeperMoves.AwayUp || Act == KeeperAct.Leap && _fromOutside && Time < LeapUp(0);

        /// <summary>Foes may come now and fight for it.</summary>
        public bool WantsFoes => Act == KeeperAct.Away && Time >= KeeperMoves.AwayGoes && Time < KeeperMoves.AwayGoes + _config.AwayTime - 3f;

        /// <summary>All of them that were to come have fallen: it climbs back sooner.</summary>
        public void FoesAreGone() => _foesGone |= Act == KeeperAct.Away;

        /// <summary>
        /// Its shadow on the floor, and that of the lantern when it comes in from outside: where, how wide (m), how dark (0 to 1). While the
        /// great echo hangs up there it has none; as it falls, it grows from a point to all of it.
        /// </summary>
        public Vector2 ShadowAt => _leapTo;
        public float ShadowWide => Act == KeeperAct.Away ? _config.StrikeIn.Reach * Mathf.Lerp(0.5f, 1f, ShadowDark) : _config.Leap.Reach * Mathf.Lerp(0.06f, 1f, LeapFallen / 0.9f);
        public float ShadowDark
        {
            get
            {
                if (Act == KeeperAct.Leap)
                {
                    float fallen = LeapFallen;
                    return fallen <= 0f || fallen >= 1f ? 0f : Mathf.Lerp(0.6f, 1f, fallen);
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
        public float LeapDives(int which) => LeapUp(which) + KeeperMoves.LeapRises + _hangs[which];
        public float LeapLands(int which) => LeapDives(which) + _config.LeapFalls;

        /// <summary>How far it has fallen (0 to 1).</summary>
        float LeapFallen => Act == KeeperAct.Leap ? Mathf.Clamp01((Time - LeapDives(LeapNow)) / _config.LeapFalls) : 0f;

        /// <summary>How long it hangs up there this time: never about as long as the last time.</summary>
        float HangsFor()
        {
            _lastHang = Mathf.Repeat(_lastHang + 0.3f + 0.4f * Roll(), 1f);
            return Mathf.Lerp(_config.LeapHangs.x, _config.LeapHangs.y, _lastHang);
        }

        void TickLeap(in BossTarget target, bool found, float dt)
        {
            if (_before <= 0f)
            {
                _hangs[0] = HangsFor();
            }

            for (int which = 0; which < Leaps; which++)
            {
                if (Passed(LeapUp(which)))
                {
                    Say(KeeperEventKind.LeapsUp, Position, which);
                    _leapFrom = _leapTo = _fromOutside ? EchoMiddle : Position;
                }

                if (Passed(LeapDives(which)))
                {
                    // Only now it chooses its spot: where somebody is about to be.
                    Vector2 aim = found ? Flat(target) + Vector2.ClampMagnitude(_going[target.Id], 8f) * _config.LeapLeads : _leapFrom;
                    _leapTo = EchoMiddle + Vector2.ClampMagnitude(aim - EchoMiddle, _config.LeapFar);
                    Say(KeeperEventKind.Dives, _leapTo, which);
                }

                if (Passed(LeapLands(which)))
                {
                    Land(which);
                    _hangs[1] = which + 1 < Leaps ? HangsFor() : _hangs[1];
                }
            }

            int now = LeapNow;
            float up = LeapUp(now);
            if (found && Time < up && !_fromOutside)
            {
                Face(Flat(target), _config.EchoTurn, dt);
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
            Crushes(KeeperBlow.Leap, which, Position, _config.Leap.Reach, _config.Ring.Reach, _config.LeapHeight);
            if (which + 1 < Leaps && Pair)
            {
                TargetId = OtherThan(TargetId).Id;
            }
        }

        BossTarget OtherThan(int player) => _standing[0].Id == player ? _standing[1] : _standing[0];

        /// <summary>Something great comes down there: whoever is under it is crushed, and a ring runs out for all the others.</summary>
        /// <param name="over">Whoever is this high at that moment has jumped over it (m).</param>
        void Crushes(KeeperBlow blow, int which, Vector2 at, float wide, float ringReach, float over = float.MaxValue)
        {
            KeeperRing ring = SendRing(at, ringReach);
            foreach (BossTarget player in _players)
            {
                Vector2 off = Flat(player) - at;
                if (player.Alive && player.Position.y < over && off.magnitude <= wide + BodyReach)
                {
                    Catch(player, blow, which, off);
                    ring.Caught.Add(player.Id);
                }
            }
        }

        // ---- Echoes of those they have beaten -------------------------------------------------------------------------------

        void TickCall(in BossTarget target, bool found, float dt)
        {
            if (found)
            {
                Face(Flat(target), _config.EchoTurn * 0.4f, dt);
                for (int i = 0; i < _calls; i++)
                {
                    if (Passed(KeeperMoves.CallAt + KeeperMoves.CallAgain * i))
                    {
                        // By turns for each of them.
                        Summon(i % 2 == 1 && Pair ? OtherThan(target.Id) : target, i);
                    }
                }
            }

            if (Time >= KeeperMoves.CallAt + KeeperMoves.CallAgain * (_calls - 1) + KeeperMoves.CallOut)
            {
                // It leaves them a moment with them, and then comes as well.
                Stalk(_config.CallLeaves + _config.CallLeavesEach * _calls);
            }
        }

        /// <summary>Any of them, but never the same one twice in a row, nor two of the same at once.</summary>
        /// <param name="place">The first one leads; each of the others waits a beat longer, on another side.</param>
        void Summon(in BossTarget target, int place)
        {
            int from = _random.Next(PastKinds), kind = from;
            while (kind == _lastPast || _pasts.Exists(one => (int)one.Kind == kind && !one.Broken))
            {
                kind = (kind + 1) % PastKinds;
                if (kind == from)
                {
                    break;
                }
            }

            _lastPast = WantedPast != null ? (int)WantedPast.Value : kind;
            bool three = _calls > 2;
            var past = new KeeperPast(_pastNumber++, (KeeperPastKind)_lastPast, target.Id, Flat(target), Roll(), _radius, place * (_config.CallBeat - KeeperMoves.CallAgain),
                three ? _config.ThreeStrike : 1f, three ? _config.ThreeGo : 1f, _pasts);
            _pasts.Add(past);
            Say(KeeperEventKind.PastCame, past.At, past.Number);
        }

        void TickPasts(float dt)
        {
            for (int i = _pasts.Count - 1; i >= 0; i--)
            {
                KeeperPast past = _pasts[i];
                bool known = past.BlowAt < float.MaxValue;
                if (past.Tick(dt, _players, (id, push) => PastHits(past, id, push)))
                {
                    Say(KeeperEventKind.PastStrikes, past.At, past.Number);
                }

                if (!known && past.BlowAt < float.MaxValue)
                {
                    TakesItsTurn(past);
                }

                if (past.IsOver)
                {
                    _pasts.RemoveAt(i);
                    Say(KeeperEventKind.PastGone, past.At, past.Number);
                }
            }
        }

        /// <summary>Only the Hound's blow can't be known before it is there: then it waits until no other one falls about the same time.</summary>
        void TakesItsTurn(KeeperPast hound)
        {
            for (int again = 0; again < _pasts.Count; again++)
            {
                foreach (KeeperPast other in _pasts)
                {
                    float left = other.BlowAt - other.Time, own = hound.BlowAt - hound.Time;
                    if (other != hound && !other.Broken && left > 0f && Mathf.Abs(left - own) < BlowsApart)
                    {
                        hound.Holds(left + BlowsApart - own);
                    }
                }
            }
        }

        /// <summary>So long lies between the blows of two of them at least (s).</summary>
        const float BlowsApart = 0.5f;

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
            Say(KeeperEventKind.PastBreaks, past.At, past.Number);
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
